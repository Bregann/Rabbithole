import SectionHeader from '@/components/common/SectionHeader'
import TrackRow from '@/components/media/TrackRow'
import { useResponsive } from '@/hooks/ui/useResponsive'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { SongItem } from '@/interfaces/api/shared/SongItem'
import { MenuAnchor } from '@/interfaces/MenuAnchor'
import { makePageStyles } from '@/styles/pageStyles'
import { View } from 'react-native'

interface PlaylistSuggestionsProps {
  songs: SongItem[]
  currentSongId: string | null
  /** The song being added, so its button can't be pressed twice */
  addingSongId: string | null
  onPlay: (_index: number) => void
  onAdd: (_song: SongItem) => void
  onToggleFavourite: (_song: SongItem) => void
  onOpenArtist: (_song: SongItem) => void
  onOpenAlbum: (_song: SongItem) => void
  onMore: (_song: SongItem, _anchor: MenuAnchor | null) => void
}

/** Songs from the library that sound like the playlist, each one tap from being added to it */
export default function PlaylistSuggestions({ songs, currentSongId, addingSongId, onPlay, onAdd, onToggleFavourite, onOpenArtist, onOpenAlbum, onMore }: PlaylistSuggestionsProps) {
  const styles = useThemedStyles(makePageStyles)
  const { isDesktop } = useResponsive()

  return (
    <View style={isDesktop ? styles.section : styles.sectionCompact}>
      <SectionHeader title="Songs that fit this playlist" />
      <View>
        {songs.map((song, index) => (
          <TrackRow
            key={song.id}
            song={song}
            showCover
            showAlbum
            isCurrent={song.id === currentSongId}
            onPress={() => onPlay(index)}
            onToggleFavourite={() => onToggleFavourite(song)}
            onOpenArtist={() => onOpenArtist(song)}
            onOpenAlbum={() => onOpenAlbum(song)}
            onMore={(anchor) => onMore(song, anchor)}
            onAdd={() => onAdd(song)}
            addLabel={`Add ${song.title} to this playlist`}
            addDisabled={addingSongId !== null}
          />
        ))}
      </View>
    </View>
  )
}
