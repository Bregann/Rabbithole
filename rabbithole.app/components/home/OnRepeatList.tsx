import TrackRow from '@/components/media/TrackRow'
import { useResponsive } from '@/hooks/ui/useResponsive'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { SongItem } from '@/interfaces/api/shared/SongItem'
import { MenuAnchor } from '@/interfaces/MenuAnchor'
import { makeHomeStyles } from '@/styles/homeStyles'
import { View } from 'react-native'

interface OnRepeatListProps {
  songs: SongItem[]
  currentSongId: string | null
  onPlay: (_index: number) => void
  onOpenArtist: (_song: SongItem) => void
  onMore: (_song: SongItem, _anchor: MenuAnchor | null) => void
}

/** Most-played songs in two columns on wide screens, with big faint numbers */
export default function OnRepeatList({ songs, currentSongId, onPlay, onOpenArtist, onMore }: OnRepeatListProps) {
  const styles = useThemedStyles(makeHomeStyles)
  const { isDesktop } = useResponsive()
  const half = isDesktop ? Math.ceil(songs.length / 2) : songs.length
  const columns = isDesktop ? [songs.slice(0, half), songs.slice(half)] : [songs]

  return (
    <View style={styles.onRepeatGrid}>
      {columns.map((column, columnIndex) => (
        <View key={columnIndex} style={styles.onRepeatColumn}>
          {column.map((song, i) => {
            const index = columnIndex * half + i

            return (
              <TrackRow
                key={song.id}
                song={song}
                number={index + 1}
                bigNumber
                showCover
                trailingLabel={`${song.playCount} plays`}
                isCurrent={song.id === currentSongId}
                onPress={() => onPlay(index)}
                onOpenArtist={() => onOpenArtist(song)}
                onMore={(anchor) => onMore(song, anchor)}
              />
            )
          })}
        </View>
      ))}
    </View>
  )
}
