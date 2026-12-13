import { QueryKeys } from '@/helpers/api/QueryKeys'
import { authApiClient } from '@/helpers/api/apiClient'
import { ApiError, throwIfFailed } from '@/helpers/api/apiError'
import { totalBytes } from '@/helpers/ui/audiobookUploadHelper'
import { notificationHelper } from '@/helpers/ui/notificationHelper'
import { uploadFileReader } from '@/helpers/uploads'
import { CancelAudiobookUploadRequest } from '@/interfaces/api/audiobooks/CancelAudiobookUploadRequest'
import { CompleteAudiobookUploadDto } from '@/interfaces/api/audiobooks/CompleteAudiobookUploadDto'
import { CompleteAudiobookUploadRequest } from '@/interfaces/api/audiobooks/CompleteAudiobookUploadRequest'
import { GetAudiobookUploadDto } from '@/interfaces/api/audiobooks/GetAudiobookUploadDto'
import { StartAudiobookUploadDto } from '@/interfaces/api/audiobooks/StartAudiobookUploadDto'
import { StartAudiobookUploadRequest } from '@/interfaces/api/audiobooks/StartAudiobookUploadRequest'
import { UploadAudiobookChunkDto } from '@/interfaces/api/audiobooks/UploadAudiobookChunkDto'
import { UploadAudiobookChunkRequest } from '@/interfaces/api/audiobooks/UploadAudiobookChunkRequest'
import { PickedUploadFile } from '@/interfaces/uploads/PickedUploadFile'
import { useQueryClient } from '@tanstack/react-query'
import { useRef, useState } from 'react'

/** A chunk of several MB on a slow connection takes a while: far longer than the usual request timeout */
const CHUNK_TIMEOUT_MS = 120_000
const CHUNK_ATTEMPTS = 3
const RETRY_DELAY_MS = 2_000
const STATUS_CONFLICT = 409

export interface AudiobookUploadProgress {
  /** Checking and adding the book once every file has arrived */
  finishing: boolean
  sentBytes: number
  totalBytes: number
  /** 1-based, for "file 2 of 12" */
  fileNumber: number
  fileCount: number
}

class UploadCancelled extends Error {}

const wait = (ms: number) => new Promise((resolve) => setTimeout(resolve, ms))

const post = async <TOutput>(url: string, data: unknown): Promise<TOutput> => {
  const response = await authApiClient.post<TOutput>(url, data)
  throwIfFailed(response)
  return response.data
}

/** Where the server has the file up to: used after a 409, when the app and server disagree about what's arrived */
const receivedSoFar = async (uploadId: string, fileIndex: number): Promise<number> => {
  const response = await authApiClient.get<GetAudiobookUploadDto>('/api/AudiobookUploads/GetUpload', { params: { uploadId } })
  throwIfFailed(response)
  return response.data.files.find((file) => file.index === fileIndex)?.receivedBytes ?? 0
}

/**
 * Uploads a book in chunks: start, each file in order a chunk at a time, then complete (which checks the files and adds
 * the book). A chunk that fails is tried again, and a dropped connection only costs that chunk
 */
export function useAudiobookUpload() {
  const queryClient = useQueryClient()
  const [progress, setProgress] = useState<AudiobookUploadProgress | null>(null)
  const cancelledRef = useRef(false)

  /** Sends one chunk and returns where the file has got to: tries again on a dropped connection, and catches up after a 409 */
  const sendChunk = async (uploadId: string, file: PickedUploadFile, fileIndex: number, offset: number, length: number): Promise<number> => {
    for (let attempt = 1; ; attempt++) {
      try {
        const body = await uploadFileReader.readChunk(file, offset, length)
        const params: UploadAudiobookChunkRequest = { uploadId, fileIndex, offset }
        const response = await authApiClient.put<UploadAudiobookChunkDto>('/api/AudiobookUploads/UploadChunk', body, {
          params,
          headers: { 'Content-Type': 'application/octet-stream' },
          timeout: CHUNK_TIMEOUT_MS,
        })
        throwIfFailed(response)
        return response.data.receivedBytes
      } catch (error) {
        if (error instanceof ApiError && error.status === STATUS_CONFLICT) {
          return receivedSoFar(uploadId, fileIndex)
        }

        // Anything the server turned down (a 4xx) won't go any better the second time
        if (error instanceof ApiError || attempt >= CHUNK_ATTEMPTS || cancelledRef.current) {
          throw error
        }

        await wait(RETRY_DELAY_MS * attempt)
      }
    }
  }

  const sendFiles = async (start: StartAudiobookUploadDto, files: PickedUploadFile[]) => {
    const total = totalBytes(files)
    let sentBefore = 0

    for (let index = 0; index < files.length; index++) {
      const file = files[index]
      let offset = 0

      while (offset < file.sizeBytes) {
        if (cancelledRef.current) {
          throw new UploadCancelled()
        }

        setProgress({ finishing: false, sentBytes: sentBefore + offset, totalBytes: total, fileNumber: index + 1, fileCount: files.length })
        offset = await sendChunk(start.uploadId, file, index, offset, Math.min(start.chunkSizeBytes, file.sizeBytes - offset))
      }

      sentBefore += file.sizeBytes
    }
  }

  /** The book's id once it's in the library (null when it went in but couldn't be found by its folder); null when it failed or was cancelled */
  const upload = async (title: string, author: string, files: PickedUploadFile[]): Promise<CompleteAudiobookUploadDto | null> => {
    cancelledRef.current = false
    setProgress({ finishing: false, sentBytes: 0, totalBytes: totalBytes(files), fileNumber: 1, fileCount: files.length })
    let uploadId: string | null = null

    try {
      const request: StartAudiobookUploadRequest = { title, author, files: files.map((file) => ({ fileName: file.name, sizeBytes: file.sizeBytes })) }
      const start = await post<StartAudiobookUploadDto>('/api/AudiobookUploads/StartUpload', request)
      uploadId = start.uploadId

      await sendFiles(start, files)

      setProgress((current) => (current === null ? null : { ...current, finishing: true, sentBytes: current.totalBytes }))
      const complete: CompleteAudiobookUploadRequest = { uploadId }
      const result = await post<CompleteAudiobookUploadDto>('/api/AudiobookUploads/CompleteUpload', complete)
      uploadId = null

      queryClient.invalidateQueries({ queryKey: [QueryKeys.Audiobooks] })
      queryClient.invalidateQueries({ queryKey: [QueryKeys.Audiobook] })
      notificationHelper.success('Audiobook added')
      return result
    } catch (error) {
      if (error instanceof UploadCancelled) {
        notificationHelper.success('Upload cancelled')
      } else {
        notificationHelper.error(error instanceof Error ? error.message : "Couldn't upload the book")
      }

      return null
    } finally {
      // Whatever stopped it part way, the server shouldn't keep half a book (it clears them after a day anyway)
      if (uploadId !== null) {
        const cancel: CancelAudiobookUploadRequest = { uploadId }
        authApiClient.delete('/api/AudiobookUploads/CancelUpload', { data: cancel }).catch(() => undefined)
      }

      setProgress(null)
    }
  }

  return {
    upload,
    /** Stops after the chunk being sent, and removes what was sent */
    cancel: () => {
      cancelledRef.current = true
    },
    progress,
    isUploading: progress !== null,
  }
}
