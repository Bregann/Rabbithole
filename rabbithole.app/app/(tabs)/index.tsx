import MediaCollection, { SHELF_TILE_WIDTH } from '@/components/media/MediaCollection'
import MediaTile from '@/components/media/MediaTile'
import SectionHeader from '@/components/common/SectionHeader'
import OfflineNotice from '@/components/downloads/OfflineNotice'
import StateView from '@/components/common/StateView'
import MadeForYouShelf from '@/components/discover/MadeForYouShelf'
import TopArtistsShelf from '@/components/discover/TopArtistsShelf'
import HomeHeader from '@/components/home/HomeHeader'
import OnRepeatList from '@/components/home/OnRepeatList'
import RadioBanner from '@/components/home/RadioBanner'
import WrapUpBanner from '@/components/home/WrapUpBanner'
import { useAuth } from '@/context/authContext'
import { usePlayer } from '@/context/playerContext'
import { useCollectionActions } from '@/context/collectionActionsContext'
import { useSongActions } from '@/context/songActionsContext'
import { getGreeting } from '@/helpers/ui/greetingHelper'
import { QueryKeys } from '@/helpers/api/QueryKeys'
import { discoverQuery, homeQuery, wrapUpYearsQuery } from '@/helpers/api/queryHelper'
import { HomeSection, homeSectionNumber, radioSeedOf, recentlyPlayedBadge, recentlyPlayedIcon } from '@/helpers/ui/homeHelper'
import { albumRef, recentlyPlayedRef } from '@/helpers/ui/collectionRefHelper'
import { deviceTimeZone } from '@/helpers/ui/timeZoneHelper'
import { RecentlyPlayedItem } from '@/interfaces/api/home/GetHomeDto'
import { MenuAnchor } from '@/interfaces/MenuAnchor'
import { wrapUpSeasonYear } from '@/helpers/ui/wrapUpHelper'
import { useIsOffline } from '@/hooks/ui/useIsOffline'
import { usePagePadding } from '@/hooks/ui/usePagePadding'
import { useResponsive } from '@/hooks/ui/useResponsive'
import { useSongLinks } from '@/hooks/ui/useSongLinks'
import { useShufflePlay } from '@/hooks/player/useShufflePlay'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makePageStyles } from '@/styles/pageStyles'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { useFocusEffect, useRouter } from 'expo-router'
import { useCallback } from 'react'
import { ScrollView, View } from 'react-native'

export default function HomeScreen() {
  const styles = useThemedStyles(makePageStyles)
  const router = useRouter()
  const offline = useIsOffline()
  const { user } = useAuth()
  const { isDesktop } = useResponsive()
  const padding = usePagePadding()
  const { play, currentSong } = usePlayer()
  const { openSongActions } = useSongActions()
  const { openArtist } = useSongLinks()
  const { openCollectionActions } = useCollectionActions()
  const { shuffle, loadingSource } = useShufflePlay()
  const { data, isLoading, isError, isFetching, refetch } = useQuery(homeQuery())
  // Separate from Home's own query: ListenBrainz is slower, and Home shouldn't wait for it or fail with it
  const { data: discover } = useQuery(discoverQuery())

  // Home stays loaded behind the other pages, so coming back to it wouldn't show what's been added or played since
  const queryClient = useQueryClient()
  useFocusEffect(useCallback(() => {
    void queryClient.refetchQueries({ queryKey: [QueryKeys.Home], stale: true }, { cancelRefetch: false })
  }, [queryClient]))

  const tileWidth = isDesktop ? undefined : SHELF_TILE_WIDTH

  // In December and January Home offers the year's wrap-up, once there's something in it
  const now = new Date()
  const seasonYear = wrapUpSeasonYear(now)
  const { data: wrapUpYears } = useQuery({ ...wrapUpYearsQuery(deviceTimeZone()), enabled: seasonYear !== null })
  const showWrapUp = seasonYear !== null && (wrapUpYears?.years.some((item) => item.year === seasonYear) ?? false)

  // Discovery only shows once ListenBrainz is linked, and only shelves that have something in them
  const linked = discover !== undefined && discover.listenBrainzUsername !== null
  const madeForYou = linked ? discover.madeForYou : []
  const topArtists = linked ? discover.topArtists : []

  const visible = new Set<HomeSection>(['recentlyAdded'])
  if (data !== undefined && data.recentlyPlayed.length > 0) {
    visible.add('recentlyPlayed')
  }
  if (madeForYou.length > 0) {
    visible.add('madeForYou')
  }
  if (data !== undefined && data.onRepeat.length > 0) {
    visible.add('onRepeat')
  }
  if (topArtists.length > 0) {
    visible.add('topArtists')
  }
  const sectionNumber = (section: HomeSection) => homeSectionNumber(section, visible)

  const openAlbums = (sort: string) => router.navigate({ pathname: '/library', params: { view: 'albums', sort } })

  // A song played on its own plays again; everything else opens its page
  const openRecentlyPlayed = (item: RecentlyPlayedItem) => {
    switch (item.kind) {
      case 'Album':
        return router.push({ pathname: '/album/[id]', params: { id: item.id } })
      case 'Playlist':
        return router.push({ pathname: '/playlist/[id]', params: { id: item.id } })
      case 'Artist':
        return router.push({ pathname: '/artist/[id]', params: { id: item.id } })
      case 'Radio': {
        const seed = radioSeedOf(item.id)
        return seed !== null && router.push({ pathname: '/radio/[kind]/[id]', params: seed })
      }
      case 'Song':
        return item.song !== null && play([item.song], 0, { kind: 'recent', id: null, name: 'Recently played' })
    }
  }

  const openRecentlyPlayedActions = (item: RecentlyPlayedItem) => {
    const song = item.song
    if (item.kind === 'Song') {
      return song !== null ? (anchor: MenuAnchor | null) => openSongActions({ song, anchor }) : undefined
    }

    return item.kind === 'Radio' ? undefined : (anchor: MenuAnchor | null) => {
      const ref = recentlyPlayedRef(item, anchor)
      if (ref !== null) {
        openCollectionActions(ref)
      }
    }
  }

  return (
    <ScrollView style={styles.screen} contentContainerStyle={[styles.page, !isDesktop && styles.pageCompact, padding]}>
      <HomeHeader
        greeting={getGreeting()}
        username={user?.username ?? ''}
        stats={data?.stats}
        compact={!isDesktop}
        shufflingSource={loadingSource}
        onShuffle={shuffle}
        onOpenAccount={() => router.push('/settings')}
      />

      {offline && (
        <OfflineNotice
          message="What you've downloaded still plays."
          onShowDownloads={() => router.navigate({ pathname: '/library', params: { view: 'downloads' } })}
          onRetry={() => void refetch()}
          retrying={isFetching}
        />
      )}

      {showWrapUp && seasonYear !== null && !offline && (
        <WrapUpBanner
          year={seasonYear}
          isFinished={seasonYear < now.getFullYear()}
          onOpen={() => router.push({ pathname: '/wrap-up', params: { year: String(seasonYear) } })}
        />
      )}

      {!offline && <RadioBanner onOpen={() => router.push('/stations')} />}

      {isLoading && <StateView kind="loading" />}
      {isError && !offline && <StateView kind="error" message="Home couldn't load. Is Navidrome running?" onRetry={refetch} />}

      {data !== undefined && (
        <>
          {data.recentlyPlayed.length > 0 && (
            <View style={isDesktop ? styles.section : styles.sectionCompact}>
              <SectionHeader number={sectionNumber('recentlyPlayed')} title="Recently played" linkLabel={isDesktop ? 'View history' : undefined} onLinkPress={() => openAlbums('RecentlyPlayed')} />
              <MediaCollection shelfOnPhone singleRow>
                {data.recentlyPlayed.map((item) => (
                  <MediaTile
                    key={`${item.kind}-${item.id}`}
                    title={item.name}
                    subtitle={item.subtitle}
                    meta={isDesktop ? item.meta : null}
                    coverArtId={item.coverArtId}
                    badge={recentlyPlayedBadge(item.kind)}
                    fallbackIcon={recentlyPlayedIcon(item.kind)}
                    round={item.kind === 'Artist'}
                    width={tileWidth}
                    onPress={() => openRecentlyPlayed(item)}
                    onMore={openRecentlyPlayedActions(item)}
                  />
                ))}
              </MediaCollection>
            </View>
          )}

          <View style={isDesktop ? styles.section : styles.sectionCompact}>
            <SectionHeader number={sectionNumber('recentlyAdded')} title="Recently added" linkLabel={isDesktop ? 'View all' : undefined} onLinkPress={() => openAlbums('RecentlyAdded')} />
            {data.recentlyAdded.length === 0
              ? <StateView kind="empty" message="Albums show up here once Navidrome has scanned your music." />
              : (
                <MediaCollection shelfOnPhone singleRow>
                  {data.recentlyAdded.map((album) => (
                    <MediaTile
                      key={album.id}
                      title={album.name}
                      subtitle={album.artistName}
                      meta={isDesktop && album.year !== null ? String(album.year) : null}
                      coverArtId={album.coverArtId}
                      width={tileWidth}
                      onPress={() => router.push({ pathname: '/album/[id]', params: { id: album.id } })}
                      onMore={(anchor) => openCollectionActions(albumRef(album, anchor))}
                    />
                  ))}
                </MediaCollection>
              )}
          </View>

          {madeForYou.length > 0 && (
            <View style={isDesktop ? styles.section : styles.sectionCompact}>
              <SectionHeader number={sectionNumber('madeForYou')} title="Made for you" linkLabel={isDesktop ? 'Discover' : undefined} onLinkPress={() => router.navigate('/discover')} />
              <MadeForYouShelf playlists={madeForYou} tileWidth={tileWidth} singleRow onOpen={(id) => router.push({ pathname: '/made-for-you/[id]', params: { id } })} />
            </View>
          )}

          {data.onRepeat.length > 0 && (
            <View style={isDesktop ? styles.section : styles.sectionCompact}>
              <SectionHeader number={sectionNumber('onRepeat')} title="On repeat" />
              <OnRepeatList
                songs={data.onRepeat}
                currentSongId={currentSong?.id ?? null}
                onPlay={(index) => play(data.onRepeat, index, { kind: 'queue', id: null, name: 'On repeat' })}
                onOpenArtist={openArtist}
                onMore={(song, anchor) => openSongActions({ song, anchor })}
              />
            </View>
          )}

          {topArtists.length > 0 && (
            <View style={isDesktop ? styles.section : styles.sectionCompact}>
              <SectionHeader number={sectionNumber('topArtists')} title="Your top artists this month" linkLabel={isDesktop ? 'Discover' : undefined} onLinkPress={() => router.navigate('/discover')} />
              <TopArtistsShelf artists={topArtists} tileWidth={tileWidth} singleRow onOpenArtist={(id) => router.push({ pathname: '/artist/[id]', params: { id } })} />
            </View>
          )}
        </>
      )}
    </ScrollView>
  )
}
