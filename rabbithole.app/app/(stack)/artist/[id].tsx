import Button from '@/components/common/Button'
import MediaCollection from '@/components/common/MediaCollection'
import MediaTile from '@/components/common/MediaTile'
import SectionHeader from '@/components/common/SectionHeader'
import StateView from '@/components/common/StateView'
import TrackList from '@/components/common/TrackList'
import BackButton from '@/components/library/BackButton'
import CollectionHeader from '@/components/library/CollectionHeader'
import { usePlayer } from '@/context/playerContext'
import { useSongActions } from '@/context/songActionsContext'
import { pluralise } from '@/helpers/ui/formatHelper'
import { QueryKeys } from '@/helpers/api/QueryKeys'
import { ApiError } from '@/helpers/api/apiError'
import { getData } from '@/helpers/api/queryHelper'
import { usePagePadding } from '@/hooks/usePagePadding'
import { useResponsive } from '@/hooks/useResponsive'
import { useThemedStyles } from '@/hooks/useThemedStyles'
import { useToggleFavourite } from '@/hooks/useToggleFavourite'
import { GetArtistDto } from '@/interfaces/api/library/GetArtistDto'
import { makePageStyles } from '@/styles/pageStyles'
import { useQuery } from '@tanstack/react-query'
import { useLocalSearchParams, useRouter } from 'expo-router'
import { ScrollView, View } from 'react-native'

export default function ArtistScreen() {
  const styles = useThemedStyles(makePageStyles)
  const router = useRouter()
  const { id } = useLocalSearchParams<{ id: string }>()
  const { isDesktop } = useResponsive()
  const padding = usePagePadding()
  const { play, currentSong } = usePlayer()
  const { openSongActions } = useSongActions()
  const toggleFavourite = useToggleFavourite()
  const { data, isLoading, error, refetch } = useQuery({
    queryKey: [QueryKeys.Artist, id],
    queryFn: () => getData<GetArtistDto>('/api/Library/GetArtist', { artistId: id }),
  })

  const source = data ? { kind: 'artist' as const, id: data.id, name: data.name } : null

  return (
    <ScrollView style={styles.screen} contentContainerStyle={[styles.page, !isDesktop && styles.pageCompact, padding]}>
      <BackButton />
      {isLoading && <StateView kind="loading" />}
      {error !== null && (
        <StateView
          kind="error"
          title={error instanceof ApiError && error.status === 404 ? 'Artist not found' : undefined}
          message={error.message}
          onRetry={refetch}
        />
      )}
      {data !== undefined && source !== null && (
        <>
          <CollectionHeader
            kicker="ARTIST"
            title={data.name}
            meta={`${pluralise(data.albumCount, 'ALBUM')} · ${pluralise(data.popularSongs.length, 'TOP SONG')}`}
            coverArtId={data.coverArtId}
            round
            fallbackIcon="person"
            compact={!isDesktop}
          >
            <Button label="Play" variant="primary" icon="play" onPress={() => play(data.popularSongs, 0, source)} disabled={data.popularSongs.length === 0} />
            <Button label="Shuffle" icon="shuffle" onPress={() => play(data.popularSongs, 0, source, { shuffle: true })} disabled={data.popularSongs.length === 0} />
          </CollectionHeader>

          {data.popularSongs.length > 0 && (
            <View style={isDesktop ? styles.section : styles.sectionCompact}>
              <SectionHeader number="01" title="Popular" />
              <TrackList
                songs={data.popularSongs}
                currentSongId={currentSong?.id ?? null}
                showCover
                showAlbum
                onPlay={(index) => play(data.popularSongs, index, source)}
                onToggleFavourite={toggleFavourite}
                onMore={(song) => openSongActions({ song })}
              />
            </View>
          )}

          <View style={isDesktop ? styles.section : styles.sectionCompact}>
            <SectionHeader number={data.popularSongs.length > 0 ? '02' : '01'} title="Albums" />
            <MediaCollection>
              {data.albums.map((album) => (
                <MediaTile
                  key={album.id}
                  title={album.name}
                  subtitle={album.year !== null ? String(album.year) : pluralise(album.songCount, 'song').toLowerCase()}
                  coverArtId={album.coverArtId}
                  onPress={() => router.push({ pathname: '/album/[id]', params: { id: album.id } })}
                />
              ))}
            </MediaCollection>
          </View>
        </>
      )}
    </ScrollView>
  )
}
