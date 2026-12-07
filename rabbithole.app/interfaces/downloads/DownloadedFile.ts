import { StreamQuality } from '@/interfaces/api/enums/StreamQuality'

/** A song or cover saved on the device */
export interface DownloadedFile {
  bytes: number
  /** Songs only: the quality it was downloaded at */
  quality?: StreamQuality
}
