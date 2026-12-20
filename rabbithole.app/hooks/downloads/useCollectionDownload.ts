import { downloadManager } from '@/downloads/downloadManager'
import { downloadedSongs } from '@/downloads/downloadedCollections'
import { LARGE_DOWNLOAD_BYTES, estimateDownloadBytes } from '@/helpers/ui/downloadHelper'
import { formatBytes } from '@/helpers/ui/formatHelper'
import { qualityLabels } from '@/helpers/ui/playerHelper'
import { notificationHelper } from '@/helpers/ui/notificationHelper'
import { useDownloadStatus } from '@/hooks/downloads/useDownloadStatus'
import { formatCount } from '@/helpers/ui/formatHelper'
import { CollectionDownloadStatus } from '@/interfaces/downloads/CollectionDownloadStatus'
import { DownloadedCollection, DownloadKind } from '@/interfaces/downloads/DownloadedCollection'
import { useState } from 'react'

/** Props for the page's ConfirmModal: removing a download, or starting a big one */
export interface DownloadConfirm {
  visible: boolean
  title: string
  message: string
  confirmLabel: string
  onConfirm: () => void
  onClose: () => void
}

interface CollectionDownload {
  /** False where nothing can be kept (a web page that isn't https): hide the button */
  isSupported: boolean
  status: CollectionDownloadStatus
  /** The download button: download, try failed songs again, or ask to remove */
  press: () => void
  confirm: DownloadConfirm
}

/**
 * The download button on an album, playlist, the liked songs, an audiobook or an episode. `build` makes the download from the page's data,
 * or gives null while it's loading
 */
export function useCollectionDownload(kind: DownloadKind, id: string, name: string, build: () => DownloadedCollection | null): CollectionDownload {
  const status = useDownloadStatus(kind, id)
  const [asking, setAsking] = useState<'remove' | 'large' | null>(null)
  const close = () => setAsking(null)

  const start = (collection: DownloadedCollection) => {
    void downloadManager.download(collection)
    notificationHelper.success(`Downloading ${name}`)
  }

  const press = () => {
    if (status.state === 'incomplete') {
      void downloadManager.retry()
      return
    }

    if (status.state !== 'none') {
      setAsking('remove')
      return
    }

    const collection = build()

    if (collection === null) {
      return
    }

    if (estimateDownloadBytes(downloadedSongs(collection), downloadManager.getQuality()) > LARGE_DOWNLOAD_BYTES) {
      setAsking('large')
    } else {
      start(collection)
    }
  }

  const songs = (() => {
    const collection = asking === 'large' ? build() : null
    return collection === null ? [] : downloadedSongs(collection)
  })()

  const confirm: DownloadConfirm = asking === 'large'
    ? {
      visible: true,
      title: kind === 'audiobook' || kind === 'episode' ? `Download ${name}?` : `Download ${formatCount(songs.length)} songs?`,
      message: `That's about ${formatBytes(estimateDownloadBytes(songs, downloadManager.getQuality()))} at ${qualityLabels[downloadManager.getQuality()]}. Change the quality in Settings.`,
      confirmLabel: 'Download',
      onConfirm: () => {
        close()
        const collection = build()

        if (collection !== null) {
          start(collection)
        }
      },
      onClose: close,
    }
    : {
      visible: asking === 'remove',
      title: status.state === 'downloading' ? 'Stop downloading?' : 'Remove download?',
      message: `${name} stays in your library; it just won't play without a connection.`,
      confirmLabel: 'Remove',
      onConfirm: () => {
        close()
        void downloadManager.remove(kind, id)
      },
      onClose: close,
    }

  return { isSupported: downloadManager.isSupported(), status, press, confirm }
}
