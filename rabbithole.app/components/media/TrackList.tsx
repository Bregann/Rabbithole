import TrackRow from '@/components/media/TrackRow'
import { SongItem } from '@/interfaces/api/shared/SongItem'
import { MenuAnchor } from '@/interfaces/MenuAnchor'
import { View } from 'react-native'

interface TrackListProps {
  songs: SongItem[]
  currentSongId: string | null
  /** 'track' uses the album's track numbers, 'position' counts from 1 */
  numbering?: 'track' | 'position' | 'none'
  showCover?: boolean
  showAlbum?: boolean
  onPlay: (_index: number) => void
  onToggleFavourite: (_song: SongItem) => void
  onMore: (_song: SongItem, _index: number, _anchor: MenuAnchor | null) => void
}

export default function TrackList({ songs, currentSongId, numbering = 'position', showCover, showAlbum, onPlay, onToggleFavourite, onMore }: TrackListProps) {
  return (
    <View>
      {songs.map((song, index) => (
        <TrackRow
          key={`${song.id}-${index}`}
          song={song}
          number={numbering === 'none' ? undefined : numbering === 'track' ? song.trackNumber ?? index + 1 : index + 1}
          showCover={showCover}
          showAlbum={showAlbum}
          isCurrent={song.id === currentSongId}
          onPress={() => onPlay(index)}
          onToggleFavourite={() => onToggleFavourite(song)}
          onMore={(anchor) => onMore(song, index, anchor)}
        />
      ))}
    </View>
  )
}
