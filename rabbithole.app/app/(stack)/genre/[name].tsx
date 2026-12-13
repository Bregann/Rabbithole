import Button from '@/components/common/Button'
import SectionHeader from '@/components/common/SectionHeader'
import StateView from '@/components/common/StateView'
import MediaCollection from '@/components/media/MediaCollection'
import MediaTile from '@/components/media/MediaTile'
import TrackList from '@/components/media/TrackList'
import BackButton from '@/components/library/BackButton'
import CollectionHeader from '@/components/library/CollectionHeader'
import { usePlayer } from '@/context/playerContext'
import { useCollectionActions } from '@/context/collectionActionsContext'
import { useSongActions } from '@/context/songActionsContext'
import { ApiError } from '@/helpers/api/apiError'
import { genreAlbumsQuery, genreQuery, genreSongsQuery } from '@/helpers/api/queryHelper'
import { albumRef } from '@/helpers/ui/collectionRefHelper'
import { genreMeta } from '@/helpers/ui/genreHelper'
import { useGenreShuffle } from '@/hooks/player/useGenreShuffle'
import { useToggleFavourite } from '@/hooks/player/useToggleFavourite'
import { usePagePadding } from '@/hooks/ui/usePagePadding'
import { useResponsive } from '@/hooks/ui/useResponsive'
import { useSongLinks } from '@/hooks/ui/useSongLinks'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeLibraryStyles } from '@/styles/libraryStyles'
import { makePageStyles } from '@/styles/pageStyles'
import { useInfiniteQuery, useQuery } from '@tanstack/react-query'
import { useLocalSearchParams, useRouter } from 'expo-router'
import { ScrollView, View } from 'react-native'

export default function GenreScreen() {
  const styles = useThemedStyles(makePageStyles)
  const libraryStyles = useThemedStyles(makeLibraryStyles)
  const router = useRouter()
  const { name } = useLocalSearchParams<{ name: string }>()
  const { isDesktop } = useResponsive()
  const padding = usePagePadding()
  const { play, currentSong } = usePlayer()
  const { openSongActions } = useSongActions()
  const { openCollectionActions } = useCollectionActions()
  const toggleFavourite = useToggleFavourite()
  const { openArtist, openAlbum } = useSongLinks()
  const genreShuffle = useGenreShuffle()

  const genre = useQuery(genreQuery(name))
  // Albums and songs use Navidrome's spelling once the genre has loaded, so a link in another case still finds them
  const genreName = genre.data?.name ?? name
  const albums = useInfiniteQuery({ ...genreAlbumsQuery(genreName), enabled: genre.data !== undefined })
  const songs = useInfiniteQuery({ ...genreSongsQuery(genreName), enabled: genre.data !== undefined })

  const albumList = albums.data?.pages.flatMap((page) => page.albums) ?? []
  const songList = songs.data?.pages.flatMap((page) => page.songs) ?? []
  const source = { kind: 'genre' as const, id: genreName, name: genreName }

  return (
    <ScrollView style={styles.screen} contentContainerStyle={[styles.page, !isDesktop && styles.pageCompact, padding]}>
      <BackButton />
      {genre.isLoading && <StateView kind="loading" />}
      {genre.error !== null && (genre.error instanceof ApiError && genre.error.status === 404
        ? <StateView kind="empty" title="Genre not found" message={`Nothing in your library is tagged “${name}”.`} />
        : <StateView kind="error" message={genre.error.message} onRetry={genre.refetch} />)}
      {genre.data !== undefined && (
        <>
          <CollectionHeader
            kicker="GENRE"
            title={genre.data.name}
            meta={genreMeta(genre.data)}
            coverArtId={albumList[0]?.coverArtId ?? null}
            compact={!isDesktop}
          >
            <Button label="Play" variant="primary" icon="play" onPress={() => play(songList, 0, source)} disabled={songList.length === 0} />
            <Button label="Shuffle" icon="shuffle" onPress={() => genreShuffle.shuffle(genreName)} loading={genreShuffle.loading} />
          </CollectionHeader>

          <View style={isDesktop ? styles.section : styles.sectionCompact}>
            <SectionHeader number="01" title="Albums" />
            {albums.isLoading && <StateView kind="loading" />}
            {albums.isError && <StateView kind="error" message={albums.error.message} onRetry={albums.refetch} />}
            <MediaCollection>
              {albumList.map((album) => (
                <MediaTile
                  key={album.id}
                  title={album.name}
                  subtitle={album.artistName}
                  meta={album.year !== null ? String(album.year) : null}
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

          <View style={isDesktop ? styles.section : styles.sectionCompact}>
            <SectionHeader number="02" title="Songs" />
            {songs.isLoading && <StateView kind="loading" />}
            {songs.isError && <StateView kind="error" message={songs.error.message} onRetry={songs.refetch} />}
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
            {songs.hasNextPage && (
              <View style={libraryStyles.loadMore}>
                <Button label="More songs" onPress={() => songs.fetchNextPage()} loading={songs.isFetchingNextPage} />
              </View>
            )}
          </View>
        </>
      )}
    </ScrollView>
  )
}
