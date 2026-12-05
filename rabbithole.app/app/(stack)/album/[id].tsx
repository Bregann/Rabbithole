import Button from '@/components/common/Button'
import IconButton from '@/components/common/IconButton'
import StateView from '@/components/common/StateView'
import TrackList from '@/components/common/TrackList'
import BackButton from '@/components/library/BackButton'
import CollectionHeader from '@/components/library/CollectionHeader'
import { usePlayer } from '@/context/playerContext'
import { useSongActions } from '@/context/songActionsContext'
import { collectionMeta } from '@/helpers/ui/libraryHelper'
import { notificationHelper } from '@/helpers/ui/notificationHelper'
import { QueryKeys } from '@/helpers/api/QueryKeys'
import { ApiError } from '@/helpers/api/apiError'
import { getData } from '@/helpers/api/queryHelper'
import { usePagePadding } from '@/hooks/usePagePadding'
import { useResponsive } from '@/hooks/useResponsive'
import { useThemedStyles } from '@/hooks/useThemedStyles'
import { useToggleFavourite } from '@/hooks/useToggleFavourite'
import { GetAlbumDto } from '@/interfaces/api/library/GetAlbumDto'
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
  const { data, isLoading, error, refetch } = useQuery({
    queryKey: [QueryKeys.Album, id],
    queryFn: () => getData<GetAlbumDto>('/api/Library/GetAlbum', { albumId: id }),
  })

  const source = data ? { kind: 'album' as const, id: data.id, name: data.name } : null

  return (
    <ScrollView style={styles.screen} contentContainerStyle={[styles.page, !isDesktop && styles.pageCompact, padding]}>
      <BackButton />
      {isLoading && <StateView kind="loading" />}
      {error !== null && (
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
            meta={collectionMeta(data.songCount, data.durationSeconds, data.year)}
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
          </CollectionHeader>
          <TrackList
            songs={data.songs}
            currentSongId={currentSong?.id ?? null}
            numbering="track"
            onPlay={(index) => play(data.songs, index, source)}
            onToggleFavourite={toggleFavourite}
            onMore={(song) => openSongActions({ song })}
          />
        </>
      )}
    </ScrollView>
  )
}
