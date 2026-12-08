import MediaCollection from '@/components/media/MediaCollection'
import MediaTile from '@/components/media/MediaTile'
import Button from '@/components/common/Button'
import SectionHeader from '@/components/common/SectionHeader'
import StateView from '@/components/common/StateView'
import TrackList from '@/components/media/TrackList'
import SearchBox from '@/components/search/SearchBox'
import { usePlayer } from '@/context/playerContext'
import { useCollectionActions } from '@/context/collectionActionsContext'
import { useSongActions } from '@/context/songActionsContext'
import { pluralise } from '@/helpers/ui/formatHelper'
import { discoverFeaturesQuery, searchQuery } from '@/helpers/api/queryHelper'
import { albumRef, artistRef } from '@/helpers/ui/collectionRefHelper'
import { useDebouncedValue } from '@/hooks/ui/useDebouncedValue'
import { usePagePadding } from '@/hooks/ui/usePagePadding'
import { useResponsive } from '@/hooks/ui/useResponsive'
import { useSongLinks } from '@/hooks/ui/useSongLinks'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { useToggleFavourite } from '@/hooks/player/useToggleFavourite'
import { makePageStyles } from '@/styles/pageStyles'
import { useQuery } from '@tanstack/react-query'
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
  const { openCollectionActions } = useCollectionActions()
  const toggleFavourite = useToggleFavourite()
  const { openArtist, openAlbum } = useSongLinks()
  const [text, setText] = useState('')
  const query = useDebouncedValue(text.trim(), 300)

  const { data, isFetching, isError, error } = useQuery({ ...searchQuery(query), enabled: query !== '' })
  const { data: features } = useQuery(discoverFeaturesQuery())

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
            onOpenArtist={openArtist}
            onOpenAlbum={openAlbum}
            onMore={(song, _index, anchor) => openSongActions({ song, anchor })}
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
                onMore={(anchor) => openCollectionActions(albumRef(album, anchor))}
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
                onMore={(anchor) => openCollectionActions(artistRef(artist, anchor))}
              />
            ))}
          </MediaCollection>
        </View>
      )}

      {results !== undefined && features?.requestsEnabled === true && (
        <View style={isDesktop ? styles.section : styles.sectionCompact}>
          <SectionHeader title={nothingFound ? 'Want it?' : 'Not what you wanted?'} />
          <View style={styles.titleRow}>
            <Button label={`Request “${query}”`} icon="download" onPress={() => router.push({ pathname: '/requests', params: { query } })} />
          </View>
        </View>
      )}
    </ScrollView>
  )
}
