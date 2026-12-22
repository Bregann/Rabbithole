import { useYouTubeLibrarySync } from '@/hooks/requests/useYouTubeLibrarySync'

/** Loads Home and the library again when a YouTube download lands in it, while someone's signed in. Renders nothing */
export default function YouTubeLibrarySync() {
  useYouTubeLibrarySync()
  return null
}
