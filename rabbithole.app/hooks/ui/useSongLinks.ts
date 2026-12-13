import { SongItem } from '@/interfaces/api/shared/SongItem'
import { useRouter } from 'expo-router'

/** Opens a song's artist or album page, for the clickable names in track rows. An episode's "artist" is its podcast, a part's its audiobook */
export function useSongLinks() {
  const router = useRouter()

  return {
    openArtist: (song: SongItem) => {
      if (song.podcastId !== null) {
        router.push({ pathname: '/podcast/[id]', params: { id: String(song.podcastId) } })
      } else if (song.audiobookId !== null) {
        router.push({ pathname: '/audiobook/[id]', params: { id: String(song.audiobookId) } })
      } else if (song.artistId !== null) {
        router.push({ pathname: '/artist/[id]', params: { id: song.artistId } })
      }
    },
    openAlbum: (song: SongItem) => {
      if (song.albumId !== null) {
        router.push({ pathname: '/album/[id]', params: { id: song.albumId } })
      }
    },
  }
}
