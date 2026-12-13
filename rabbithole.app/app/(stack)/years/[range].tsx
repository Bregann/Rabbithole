import Button from '@/components/common/Button'
import Chip from '@/components/common/Chip'
import SectionHeader from '@/components/common/SectionHeader'
import StateView from '@/components/common/StateView'
import MediaCollection from '@/components/media/MediaCollection'
import MediaTile from '@/components/media/MediaTile'
import TrackList from '@/components/media/TrackList'
import BackButton from '@/components/library/BackButton'
import CollectionHeader, { CollectionLink } from '@/components/library/CollectionHeader'
import { usePlayer } from '@/context/playerContext'
import { useCollectionActions } from '@/context/collectionActionsContext'
import { useSongActions } from '@/context/songActionsContext'
import { yearAlbumsQuery, yearSongsQuery, yearsQuery } from '@/helpers/api/queryHelper'
import { albumRef } from '@/helpers/ui/collectionRefHelper'
import { decadeLabel, decadeParam, parseYearRange, yearRangeAlbumCount, yearRangeMeta } from '@/helpers/ui/yearsHelper'
import { useToggleFavourite } from '@/hooks/player/useToggleFavourite'
import { usePagePadding } from '@/hooks/ui/usePagePadding'
import { useResponsive } from '@/hooks/ui/useResponsive'
import { useSongLinks } from '@/hooks/ui/useSongLinks'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeLibraryStyles } from '@/styles/libraryStyles'
import { makePageStyles } from '@/styles/pageStyles'
import { useInfiniteQuery, useQuery } from '@tanstack/react-query'
import { useLocalSearchParams, useRouter } from 'expo-router'
import { ScrollView, Text, View } from 'react-native'

/** One release year (/years/1998) or a decade (/years/1990s) */
export default function YearsScreen() {
  const styles = useThemedStyles(makePageStyles)
  const libraryStyles = useThemedStyles(makeLibraryStyles)
  const router = useRouter()
  const { range: param } = useLocalSearchParams<{ range: string }>()
  const { isDesktop } = useResponsive()
  const padding = usePagePadding()
  const { play, currentSong } = usePlayer()
  const { openSongActions } = useSongActions()
  const { openCollectionActions } = useCollectionActions()
  const toggleFavourite = useToggleFavourite()
  const { openArtist, openAlbum } = useSongLinks()

  const range = parseYearRange(param)
  const fromYear = range?.fromYear ?? 0
  const toYear = range?.toYear ?? 0
  const overview = useQuery({ ...yearsQuery(), enabled: range !== null })
  const albums = useInfiniteQuery({ ...yearAlbumsQuery(fromYear, toYear), enabled: range !== null })
  const songs = useQuery({ ...yearSongsQuery(fromYear, toYear), enabled: range !== null })

  if (range === null) {
    return (
      <ScrollView style={styles.screen} contentContainerStyle={[styles.page, !isDesktop && styles.pageCompact, padding]}>
        <BackButton />
        <StateView kind="error" title="Not a year" message={`“${param}” isn't a year or a decade.`} />
      </ScrollView>
    )
  }

  const albumList = albums.data?.pages.flatMap((page) => page.albums) ?? []
  const songList = songs.data?.songs ?? []
  const isSample = songs.data?.isSample ?? false
  const decade = overview.data?.decades.find((item) => item.decade === range.decade)
  const source = { kind: 'years' as const, id: param, name: range.label }

  // A year links up to its decade; a decade lists its years further down
  const links: CollectionLink[] = range.kind === 'year'
    ? [{
      key: 'decade',
      label: decadeLabel(range.decade),
      accessibilityLabel: `Open the ${decadeLabel(range.decade)}`,
      onPress: () => router.push({ pathname: '/years/[range]', params: { range: decadeParam(range.decade) } }),
    }]
    : []

  return (
    <ScrollView style={styles.screen} contentContainerStyle={[styles.page, !isDesktop && styles.pageCompact, padding]}>
      <BackButton />
      <CollectionHeader
        kicker={range.kind === 'year' ? 'RELEASED IN' : 'DECADE'}
        title={range.label}
        meta={yearRangeMeta(yearRangeAlbumCount(range, overview.data?.decades), songs.data ? songList.length : null, isSample)}
        links={links}
        coverArtId={albumList[0]?.coverArtId ?? null}
        compact={!isDesktop}
      >
        <Button label="Play" variant="primary" icon="play" onPress={() => play(songList, 0, source)} disabled={songList.length === 0} />
        <Button
          label="Shuffle"
          icon="shuffle"
          onPress={() => play(songList, Math.floor(Math.random() * songList.length), source, { shuffle: true })}
          disabled={songList.length === 0}
        />
      </CollectionHeader>

      {range.kind === 'decade' && decade !== undefined && decade.years.length > 1 && (
        <View style={libraryStyles.yearChips}>
          {decade.years.map((year) => (
            <Chip
              key={year.year}
              label={String(year.year)}
              active={false}
              onPress={() => router.push({ pathname: '/years/[range]', params: { range: String(year.year) } })}
            />
          ))}
        </View>
      )}

      <View style={isDesktop ? styles.section : styles.sectionCompact}>
        <SectionHeader number="01" title="Albums" />
        {albums.isLoading && <StateView kind="loading" />}
        {albums.isError && <StateView kind="error" message={albums.error.message} onRetry={albums.refetch} />}
        {albums.isSuccess && albumList.length === 0 && (
          <StateView kind="empty" title="Nothing from then" message={`None of your albums were released in ${range.kind === 'year' ? range.label : `the ${range.label}`}.`} />
        )}
        <MediaCollection>
          {albumList.map((album) => (
            <MediaTile
              key={album.id}
              title={album.name}
              subtitle={album.artistName}
              meta={range.kind === 'decade' && album.year !== null ? String(album.year) : null}
              coverArtId={album.coverArtId}
              onPress={() => router.push({ pathname: '/album/[id]', params: { id: album.id } })}
              onMore={(anchor) => openCollectionActions(albumRef(album, anchor))}
            />
          ))}
        </MediaCollection>
        {albums.hasNextPage && (
          <View style={libraryStyles.loadMore}>
            <Button label="More albums" onPress={() => albums.fetchNextPage()} loading={albums.isFetchingNextPage} />
          </View>
        )}
      </View>

      {songList.length > 0 && (
        <View style={isDesktop ? styles.section : styles.sectionCompact}>
          <SectionHeader number="02" title="Songs" />
          {isSample && (
            <Text style={libraryStyles.sampleNote}>
              {`There are too many to list, so these are ${songList.length} picked at random from ${range.kind === 'year' ? range.label : `the ${range.label}`}.`}
            </Text>
          )}
          <TrackList
            songs={songList}
            currentSongId={currentSong?.id ?? null}
            showCover
            showAlbum
            onPlay={(index) => play(songList, index, source)}
            onToggleFavourite={toggleFavourite}
            onOpenArtist={openArtist}
            onOpenAlbum={openAlbum}
            onMore={(song, _index, anchor) => openSongActions({ song, anchor })}
          />
        </View>
      )}
      {songs.isError && <StateView kind="error" message={songs.error.message} onRetry={songs.refetch} />}
    </ScrollView>
  )
}
