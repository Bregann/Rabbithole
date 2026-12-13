import Button from '@/components/common/Button'
import ConfirmModal from '@/components/modals/ConfirmModal'
import DownloadButton from '@/components/downloads/DownloadButton'
import IconButton from '@/components/common/IconButton'
import StateView from '@/components/common/StateView'
import TrackList from '@/components/media/TrackList'
import BackButton from '@/components/library/BackButton'
import CollectionHeader, { CollectionLink } from '@/components/library/CollectionHeader'
import { usePlayer } from '@/context/playerContext'
import { albumDownload } from '@/downloads/downloadedCollections'
import { useSongActions } from '@/context/songActionsContext'
import { collectionMeta } from '@/helpers/ui/libraryHelper'
import { notificationHelper } from '@/helpers/ui/notificationHelper'
import { ApiError } from '@/helpers/api/apiError'
import { albumQuery } from '@/helpers/api/queryHelper'
import { useCollectionDownload } from '@/hooks/downloads/useCollectionDownload'
import { usePagePadding } from '@/hooks/ui/usePagePadding'
import { useResponsive } from '@/hooks/ui/useResponsive'
import { useSongLinks } from '@/hooks/ui/useSongLinks'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { useToggleFavourite } from '@/hooks/player/useToggleFavourite'
import { makePageStyles } from '@/styles/pageStyles'
import { useQuery } from '@tanstack/react-query'
import { useLocalSearchParams, useRouter } from 'expo-router'
import { ScrollView } from 'react-native'

export default function AlbumScreen() {
  const styles = useThemedStyles(makePageStyles)
  const router = useRouter()
  const { id } = useLocalSearchParams<{ id: string }>()
  const { isDesktop } = useResponsive()
  const padding = usePagePadding()
  const { play, addToEnd, currentSong } = usePlayer()
  const { openSongActions, openAddToPlaylist } = useSongActions()
  const toggleFavourite = useToggleFavourite()
  const { openArtist } = useSongLinks()
  const { data, isLoading, error, refetch } = useQuery(albumQuery(id))
  const download = useCollectionDownload('album', id, data?.name ?? 'This album', () => (data ? albumDownload(data, Date.now()) : null))

  const source = data ? { kind: 'album' as const, id: data.id, name: data.name } : null

  // The release year and each genre open their own pages
  const links: CollectionLink[] = data === undefined
    ? []
    : [
      ...(data.year !== null && data.year > 0
        ? [{
          key: 'year',
          label: String(data.year),
          accessibilityLabel: `More from ${data.year}`,
          onPress: () => router.push({ pathname: '/years/[range]', params: { range: String(data.year) } }),
        }]
        : []),
      ...data.genres.map((genre) => ({
        key: `genre-${genre}`,
        label: genre,
        accessibilityLabel: `More ${genre}`,
        onPress: () => router.push({ pathname: '/genre/[name]', params: { name: genre } }),
      })),
    ]

  return (
    <ScrollView style={styles.screen} contentContainerStyle={[styles.page, !isDesktop && styles.pageCompact, padding]}>
      <BackButton />
      {isLoading && <StateView kind="loading" />}
      {error !== null && data === undefined && (
        <StateView
          kind="error"
          title={error instanceof ApiError && error.status === 404 ? 'Album not found' : undefined}
          message={error.message}
          onRetry={refetch}
        />
      )}
      {data !== undefined && source !== null && (
        <>
          <CollectionHeader
            kicker="ALBUM"
            title={data.name}
            subtitle={data.artistName}
            onSubtitlePress={data.artistId ? () => router.push({ pathname: '/artist/[id]', params: { id: data.artistId! } }) : undefined}
            meta={collectionMeta(data.songCount, data.durationSeconds)}
            links={links}
            coverArtId={data.coverArtId}
            compact={!isDesktop}
          >
            <Button label="Play" variant="primary" icon="play" onPress={() => play(data.songs, 0, source)} disabled={data.songs.length === 0} />
            <Button label="Shuffle" icon="shuffle" onPress={() => play(data.songs, Math.floor(Math.random() * data.songs.length), source, { shuffle: true })} disabled={data.songs.length === 0} />
            <IconButton
              icon="addToQueue"
              label="Add album to queue"
              onPress={() => {
                addToEnd(data.songs)
                notificationHelper.success('Added to queue')
              }}
            />
            <IconButton icon="playlists" label="Add album to a playlist" onPress={() => openAddToPlaylist(data.songs)} />
            {download.isSupported && <DownloadButton status={download.status} onPress={download.press} />}
          </CollectionHeader>
          <TrackList
            songs={data.songs}
            currentSongId={currentSong?.id ?? null}
            numbering="track"
            onPlay={(index) => play(data.songs, index, source)}
            onToggleFavourite={toggleFavourite}
            onOpenArtist={openArtist}
            onMore={(song, _index, anchor) => openSongActions({ song, anchor })}
          />
          <ConfirmModal {...download.confirm} />
        </>
      )}
    </ScrollView>
  )
}
