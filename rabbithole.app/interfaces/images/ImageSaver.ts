/**
 * Hands an image the API draws to the person: a download on the web and desktop, the share sheet on Android (where
 * they can save it to their photos or files, or post it). Implemented by helpers/images/native and helpers/images/web.
 */
export interface ImageSaver {
  /** What the button that saves the image says on this platform */
  actionLabel: string
  /** Fetches the image at `url` (an API address) and saves or shares it as `fileName`. Rejects when it can't be fetched */
  save: (_url: string, _fileName: string) => Promise<void>
}
