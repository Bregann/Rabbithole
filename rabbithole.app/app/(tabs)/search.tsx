import MediaCollection from '@/components/common/MediaCollection'
import MediaTile from '@/components/common/MediaTile'
import SectionHeader from '@/components/common/SectionHeader'
import StateView from '@/components/common/StateView'
import TrackList from '@/components/common/TrackList'
import SearchBox from '@/components/search/SearchBox'
import { usePlayer } from '@/context/playerContext'
import { useSongActions } from '@/context/songActionsContext'
import { pluralise } from '@/helpers/ui/formatHelper'
import { QueryKeys } from '@/helpers/api/QueryKeys'
import { getData } from '@/helpers/api/queryHelper'
import { useDebouncedValue } from '@/hooks/useDebouncedValue'
import { usePagePadding } from '@/hooks/usePagePadding'
import { useResponsive } from '@/hooks/useResponsive'
import { useThemedStyles } from '@/hooks/useThemedStyles'
import { useToggleFavourite } from '@/hooks/useToggleFavourite'
import { SearchLibraryDto } from '@/interfaces/api/library/SearchLibraryDto'
import { makePageStyles } from '@/styles/pageStyles'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { useRouter } from 'expo-router'
import { useState } from 'react'
import { ScrollView, Text, View } from 'react-native'

export default function SearchScreen() {
  const styles = useThemedStyles(makePageStyles)
  const router = useRouter()
  const { isDesktop } = useResponsive()
  const padding = usePagePadding()
  const { play, currentSong } = usePlayer()
  const { openSongActions } = useSongActions()
  const toggleFavourite = useToggleFavourite()
  const [text, setText] = useState('')
  const query = useDebouncedValue(text.trim(), 300)

  const { data, isFetching, isError, error } = useQuery({
    queryKey: [QueryKeys.Search, query],
    queryFn: () => getData<SearchLibraryDto>('/api/Library/Search', { query }),
    enabled: query !== '',
    placeholderData: keepPreviousData,
  })

  const results = query === '' ? undefined : data
  const nothingFound = results !== undefined && results.songs.length + results.albums.length + results.artists.length === 0
  const source = { kind: 'search' as const, id: null, name: `“${query}”` }

  return (
    <ScrollView style={styles.screen} contentContainerStyle={[styles.page, !isDesktop && styles.pageCompact, padding]} keyboardShouldPersistTaps="handled">
      <View style={styles.section}>
        <Text style={[styles.title, !isDesktop && styles.titleCompact]} accessibilityRole="header">Search</Text>
        <SearchBox value={text} onChange={setText} />
      </View>

      {query === '' && <StateView kind="empty" title="Find anything in your library" message="Search by song, album or artist name." />}
      {isError && <StateView kind="error" message={error.message} />}
      {isFetching && results === undefined && <StateView kind="loading" />}
      {nothingFound && <StateView kind="empty" title="Nothing found" message={`No songs, albums or artists match “${query}”.`} />}

      {results !== undefined && results.songs.length > 0 && (
        <View style={isDesktop ? styles.section : styles.sectionCompact}>
          <SectionHeader number="01" title={`Songs · ${pluralise(results.songs.length, 'result').toLowerCase()}`} />
          <TrackList
            songs={results.songs}
            currentSongId={currentSong?.id ?? null}
            numbering="none"
            showCover
            showAlbum
            onPlay={(index) => play(results.songs, index, source)}
            onToggleFavourite={toggleFavourite}
            onMore={(song) => openSongActions({ song })}
          />
        </View>
      )}

      {results !== undefined && results.albums.length > 0 && (
        <View style={isDesktop ? styles.section : styles.sectionCompact}>
          <SectionHeader number={results.songs.length > 0 ? '02' : '01'} title="Albums" />
          <MediaCollection>
            {results.albums.map((album) => (
              <MediaTile
                key={album.id}
                title={album.name}
                subtitle={album.artistName}
                coverArtId={album.coverArtId}
                onPress={() => router.push({ pathname: '/album/[id]', params: { id: album.id } })}
              />
            ))}
          </MediaCollection>
        </View>
      )}

      {results !== undefined && results.artists.length > 0 && (
        <View style={isDesktop ? styles.section : styles.sectionCompact}>
          <SectionHeader title="Artists" />
          <MediaCollection>
            {results.artists.map((artist) => (
              <MediaTile
                key={artist.id}
                title={artist.name}
                subtitle={pluralise(artist.albumCount, 'album').toLowerCase()}
                coverArtId={artist.coverArtId}
                round
                fallbackIcon="person"
                onPress={() => router.push({ pathname: '/artist/[id]', params: { id: artist.id } })}
              />
            ))}
          </MediaCollection>
        </View>
      )}
    </ScrollView>
  )
}
