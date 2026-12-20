import Button from '@/components/common/Button'
import IconButton from '@/components/common/IconButton'
import ListRow from '@/components/media/ListRow'
import ConfirmModal from '@/components/modals/ConfirmModal'
import DownloadButton from '@/components/downloads/DownloadButton'
import DownloadRow from '@/components/downloads/DownloadRow'
import OfflineNotice from '@/components/downloads/OfflineNotice'
import MediaCollection from '@/components/media/MediaCollection'
import MediaTile from '@/components/media/MediaTile'
import StateView from '@/components/common/StateView'
import TextInputModal from '@/components/modals/TextInputModal'
import TrackList from '@/components/media/TrackList'
import DecadeRow from '@/components/library/DecadeRow'
import GenreTile from '@/components/library/GenreTile'
import LibraryChips from '@/components/library/LibraryChips'
import LibraryToolbar from '@/components/library/LibraryToolbar'
import { usePlayer } from '@/context/playerContext'
import { useCollectionActions } from '@/context/collectionActionsContext'
import { downloadedName, likedDownload } from '@/downloads/downloadedCollections'
import { downloadManager } from '@/downloads/downloadManager'
import { useSongActions } from '@/context/songActionsContext'
import { formatBytes, pluralise } from '@/helpers/ui/formatHelper'
import {
  LibraryView, PlaylistSort, albumMeta, albumSortLabels, artistMeta, isLibraryView, isPlaylistSort, nextAlbumSort, nextPlaylistSort, playlistMeta,
  playlistSortLabels, sortPlaylists,
} from '@/helpers/ui/libraryHelper'
import { useMutationPost } from '@/helpers/mutations/useMutationPost'
import { QueryKeys } from '@/helpers/api/QueryKeys'
import { albumsQuery, artistsQuery, genresQuery, likedSongsQuery, playlistsQuery, yearsQuery } from '@/helpers/api/queryHelper'
import { albumRef, artistRef, downloadedRef, playlistRef } from '@/helpers/ui/collectionRefHelper'
import { decadeParam } from '@/helpers/ui/yearsHelper'
import { useCollectionDownload } from '@/hooks/downloads/useCollectionDownload'
import { useIsOffline } from '@/hooks/ui/useIsOffline'
import { useDownloads } from '@/hooks/downloads/useDownloads'
import { usePagePadding } from '@/hooks/ui/usePagePadding'
import { useResponsive } from '@/hooks/ui/useResponsive'
import { useSongLinks } from '@/hooks/ui/useSongLinks'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { useToggleFavourite } from '@/hooks/player/useToggleFavourite'
import { AlbumSort } from '@/interfaces/api/enums/AlbumSort'
import { CreatePlaylistDto } from '@/interfaces/api/playlists/CreatePlaylistDto'
import { CreatePlaylistRequest } from '@/interfaces/api/playlists/CreatePlaylistRequest'
import { DownloadedCollection, LIKED_DOWNLOAD_ID } from '@/interfaces/downloads/DownloadedCollection'
import { makeLibraryStyles } from '@/styles/libraryStyles'
import { makePageStyles } from '@/styles/pageStyles'
import { useInfiniteQuery, useQuery } from '@tanstack/react-query'
import { useLocalSearchParams, useRouter } from 'expo-router'
import { useState } from 'react'
import { ScrollView, Text, View } from 'react-native'

const albumSorts: AlbumSort[] = ['RecentlyAdded', 'RecentlyPlayed', 'MostPlayed', 'Alphabetical']

export default function LibraryScreen() {
  const styles = useThemedStyles(makePageStyles)
  const libraryStyles = useThemedStyles(makeLibraryStyles)
  const router = useRouter()
  const params = useLocalSearchParams<{ view?: string, sort?: string, playlistSort?: string }>()
  const { isDesktop } = useResponsive()
  const padding = usePagePadding()
  const { play, currentSong } = usePlayer()
  const { openSongActions } = useSongActions()
  const { openCollectionActions } = useCollectionActions()
  const toggleFavourite = useToggleFavourite()
  const { openArtist, openAlbum } = useSongLinks()
  const [creating, setCreating] = useState(false)
  const [removing, setRemoving] = useState<DownloadedCollection | null>(null)
  const downloads = useDownloads()
  const offline = useIsOffline()

  const view: LibraryView = isLibraryView(params.view) ? params.view : 'playlists'
  const sort: AlbumSort = albumSorts.includes(params.sort as AlbumSort) ? params.sort as AlbumSort : 'RecentlyAdded'
  const playlistSort: PlaylistSort = isPlaylistSort(params.playlistSort) ? params.playlistSort : 'Name'

  // Only the open view's list loads
  const playlists = useQuery({ ...playlistsQuery(), enabled: view === 'playlists' })
  const albums = useInfiniteQuery({ ...albumsQuery(sort), enabled: view === 'albums' })
  const artists = useQuery({ ...artistsQuery(), enabled: view === 'artists' })
  const liked = useQuery({ ...likedSongsQuery(), enabled: view === 'songs' })
  const genres = useQuery({ ...genresQuery(), enabled: view === 'genres' })
  const years = useQuery({ ...yearsQuery(), enabled: view === 'years' })
  const likedDownloadState = useCollectionDownload('liked', LIKED_DOWNLOAD_ID, 'Your liked songs', () => (liked.data ? likedDownload(liked.data, Date.now()) : null))

  const createPlaylist = useMutationPost<CreatePlaylistRequest, CreatePlaylistDto>({
    url: '/api/Playlists/CreatePlaylist',
    invalidateQueries: [[QueryKeys.Playlists]],
    onSuccess: (data) => {
      setCreating(false)
      if (data !== undefined) {
        router.push({ pathname: '/playlist/[id]', params: { id: data.id } })
      }
    },
  })

  const albumList = albums.data?.pages.flatMap((page) => page.albums) ?? []
  const likedSource = { kind: 'liked' as const, id: null, name: 'Liked songs' }
  const showDownloads = () => router.setParams({ view: 'downloads' })

  /** The open view's query, so the offline notice can ask the server again (Android never says the connection is back) */
  const viewQuery = { playlists, albums, artists, songs: liked, genres, years, downloads: null }[view]

  /** A list that didn't load: offline, the notice above already says why (and has Try again), so nothing more; otherwise the error */
  const failed = (error: Error, retry: () => void) => (offline ? null : <StateView kind="error" message={error.message} onRetry={retry} />)

  const renderDownloadList = (collections: DownloadedCollection[]) => (
    <View>
      {collections.map((collection) => (
        <DownloadRow
          key={`${collection.kind}:${collection.id}`}
          collection={collection}
          onPress={() => {
            if (collection.kind === 'liked') {
              router.setParams({ view: 'songs' })
            } else {
              router.push({ pathname: collection.kind === 'album' ? '/album/[id]' : '/playlist/[id]', params: { id: collection.id } })
            }
          }}
          onMore={collection.kind === 'liked' ? undefined : (anchor) => {
            const ref = downloadedRef(collection, anchor)

            if (ref !== null) {
              openCollectionActions(ref)
            }
          }}
          onRemove={() => setRemoving(collection)}
        />
      ))}
    </View>
  )

  /** Offline, Playlists and Albums show the ones that are downloaded, A to Z, rather than an error */
  const renderDownloadedOnly = (kind: 'playlist' | 'album') => {
    // Until the saved index is read the list is empty, which would say nothing's downloaded
    if (!downloads.isLoaded) {
      return <StateView kind="loading" />
    }

    const noun = kind === 'playlist' ? 'PLAYLIST' : 'ALBUM'
    const collections = downloads.collections
      .filter((collection) => collection.kind === kind)
      .sort((a, b) => downloadedName(a).localeCompare(downloadedName(b), undefined, { sensitivity: 'base', numeric: true }))

    if (collections.length === 0) {
      return <StateView kind="empty" title={`No ${noun.toLowerCase()}s downloaded`} message={`Download ${kind === 'playlist' ? 'a playlist' : 'an album'} with the arrow beside Play, and it'll be here without a connection.`} />
    }

    return (
      <>
        <LibraryToolbar countLabel={`${pluralise(collections.length, `DOWNLOADED ${noun}`)}`} />
        {renderDownloadList(collections)}
      </>
    )
  }

  const renderContent = () => {
    switch (view) {
      case 'playlists':
        // Offline, only the downloaded ones: the saved list has playlists that can't be opened without the server
        if (offline) {
          return renderDownloadedOnly('playlist')
        }
        if (playlists.isLoading) {
          return <StateView kind="loading" />
        }
        if (playlists.isError && playlists.data === undefined) {
          return <StateView kind="error" message={playlists.error.message} onRetry={playlists.refetch} />
        }
        return (
          <>
            <LibraryToolbar
              countLabel={pluralise(playlists.data?.playlists.length ?? 0, 'PLAYLIST')}
              sortLabel={playlistSortLabels[playlistSort]}
              onSortPress={() => router.setParams({ playlistSort: nextPlaylistSort(playlistSort) })}
            />
            {playlists.data?.playlists.length === 0 && <StateView kind="empty" title="No playlists yet" message="Make one with the + button." />}
            <View>
              {sortPlaylists(playlists.data?.playlists ?? [], playlistSort).map((playlist) => (
                <ListRow
                  key={playlist.id}
                  title={playlist.name}
                  meta={playlistMeta(playlist)}
                  coverArtId={playlist.coverArtId}
                  fallbackIcon="playlists"
                  onPress={() => router.push({ pathname: '/playlist/[id]', params: { id: playlist.id } })}
                  onMore={(anchor) => openCollectionActions(playlistRef(playlist, anchor))}
                />
              ))}
            </View>
          </>
        )

      case 'albums':
        if (offline) {
          return renderDownloadedOnly('album')
        }
        if (albums.isLoading) {
          return <StateView kind="loading" />
        }
        if (albums.isError && albums.data === undefined) {
          return <StateView kind="error" message={albums.error.message} onRetry={albums.refetch} />
        }
        return (
          <>
            <LibraryToolbar
              countLabel={albums.hasNextPage ? `${albumList.length}+ ALBUMS` : pluralise(albumList.length, 'ALBUM')}
              sortLabel={albumSortLabels[sort]}
              onSortPress={() => router.setParams({ sort: nextAlbumSort(sort) })}
            />
            {isDesktop
              ? (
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
              )
              : (
                <View>
                  {albumList.map((album) => (
                    <ListRow
                      key={album.id}
                      title={album.name}
                      meta={albumMeta(album).toUpperCase()}
                      coverArtId={album.coverArtId}
                      onPress={() => router.push({ pathname: '/album/[id]', params: { id: album.id } })}
                      onMore={(anchor) => openCollectionActions(albumRef(album, anchor))}
                    />
                  ))}
                </View>
              )}
            {albums.hasNextPage && (
              <View style={libraryStyles.loadMore}>
                <Button label="Load more" onPress={() => albums.fetchNextPage()} loading={albums.isFetchingNextPage} />
              </View>
            )}
          </>
        )

      case 'artists':
        if (artists.isLoading) {
          return <StateView kind="loading" />
        }
        if (artists.isError && artists.data === undefined) {
          return failed(artists.error, artists.refetch)
        }
        return (
          <>
            <LibraryToolbar countLabel={pluralise(artists.data?.artists.length ?? 0, 'ARTIST')} />
            {isDesktop
              ? (
                <MediaCollection>
                  {artists.data?.artists.map((artist) => (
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
              )
              : (
                <View>
                  {artists.data?.artists.map((artist) => (
                    <ListRow
                      key={artist.id}
                      title={artist.name}
                      meta={artistMeta(artist)}
                      coverArtId={artist.coverArtId}
                      round
                      fallbackIcon="person"
                      onPress={() => router.push({ pathname: '/artist/[id]', params: { id: artist.id } })}
                      onMore={(anchor) => openCollectionActions(artistRef(artist, anchor))}
                    />
                  ))}
                </View>
              )}
          </>
        )

      case 'genres':
        if (genres.isLoading) {
          return <StateView kind="loading" />
        }
        if (genres.isError && genres.data === undefined) {
          return failed(genres.error, genres.refetch)
        }
        return (
          <>
            <LibraryToolbar countLabel={pluralise(genres.data?.genres.length ?? 0, 'GENRE')} />
            {genres.data?.genres.length === 0 && <StateView kind="empty" title="No genres yet" message="Songs tagged with a genre show up here." />}
            <MediaCollection>
              {genres.data?.genres.map((genre) => (
                <GenreTile key={genre.name} genre={genre} onPress={() => router.push({ pathname: '/genre/[name]', params: { name: genre.name } })} />
              ))}
            </MediaCollection>
          </>
        )

      case 'years':
        if (years.isLoading) {
          return <StateView kind="loading" />
        }
        if (years.isError && years.data === undefined) {
          return failed(years.error, years.refetch)
        }
        return (
          <>
            <LibraryToolbar countLabel={pluralise(years.data?.decades.length ?? 0, 'DECADE')} />
            {years.data?.decades.length === 0 && <StateView kind="empty" title="No release years yet" message="Albums tagged with the year they came out show up here." />}
            <View>
              {years.data?.decades.map((decade) => (
                <DecadeRow
                  key={decade.decade}
                  decade={decade}
                  compact={!isDesktop}
                  onOpenDecade={() => router.push({ pathname: '/years/[range]', params: { range: decadeParam(decade.decade) } })}
                  onOpenYear={(year) => router.push({ pathname: '/years/[range]', params: { range: String(year) } })}
                />
              ))}
            </View>
          </>
        )

      case 'songs': {
        if (liked.isLoading) {
          return <StateView kind="loading" />
        }
        if (liked.isError && liked.data === undefined) {
          return failed(liked.error, liked.refetch)
        }
        const songs = liked.data?.songs ?? []
        return (
          <>
            <LibraryToolbar countLabel={`${pluralise(songs.length, 'LIKED SONG')}`} />
            {songs.length === 0
              ? <StateView kind="empty" title="No liked songs" message="Tap the heart on a song and it'll show up here." />
              : (
                <>
                  <View style={{ flexDirection: 'row', gap: 10 }}>
                    <Button label="Play" variant="primary" icon="play" onPress={() => play(songs, 0, likedSource)} />
                    <Button label="Shuffle" icon="shuffle" onPress={() => play(songs, 0, likedSource, { shuffle: true })} />
                    {likedDownloadState.isSupported && <DownloadButton status={likedDownloadState.status} onPress={likedDownloadState.press} />}
                  </View>
                  <ConfirmModal {...likedDownloadState.confirm} />
                  <TrackList
                    songs={songs}
                    currentSongId={currentSong?.id ?? null}
                    showCover
                    showAlbum
                    onPlay={(index) => play(songs, index, likedSource)}
                    onToggleFavourite={toggleFavourite}
                    onOpenArtist={openArtist}
                    onOpenAlbum={openAlbum}
                    onMore={(song, _index, anchor) => openSongActions({ song, anchor })}
                  />
                </>
              )}
          </>
        )
      }

      case 'downloads':
        if (downloads.collections.length === 0) {
          return (
            <StateView
              kind="empty"
              title="Nothing downloaded"
              message="Download an album, a playlist or your liked songs with the arrow beside Play, and it'll play without a connection."
            />
          )
        }
        return (
          <>
            <LibraryToolbar countLabel={`${pluralise(downloads.collections.length, 'DOWNLOAD')} · ${formatBytes(downloads.totalBytes).toUpperCase()}`} />
            {renderDownloadList(downloads.collections)}
          </>
        )
    }
  }

  return (
    <ScrollView style={styles.screen} contentContainerStyle={[styles.page, styles.pageCompact, { gap: 14 }, padding]}>
      <View style={styles.titleRow}>
        <Text style={[styles.title, !isDesktop && styles.titleCompact, styles.titleFlex]} accessibilityRole="header">Library</Text>
        {!isDesktop && <IconButton icon="search" label="Search library" size={44} iconSize={22} onPress={() => router.navigate('/search')} />}
        <IconButton icon="plus" label="New playlist" size={44} iconSize={24} onPress={() => setCreating(true)} />
      </View>
      <LibraryChips
        view={view}
        onChange={(next) => router.setParams({ view: next })}
        onOpenPodcasts={() => router.push('/podcasts')}
        onOpenAudiobooks={() => router.push('/audiobooks')}
      />
      {offline && view !== 'downloads' && (
        <OfflineNotice
          message="Only what you've downloaded plays until you're back online."
          onShowDownloads={showDownloads}
          onRetry={viewQuery === null ? undefined : () => void viewQuery.refetch()}
          retrying={viewQuery?.isFetching ?? false}
        />
      )}
      {renderContent()}
      <ConfirmModal
        visible={removing !== null}
        title="Remove download?"
        message={`${removing === null ? '' : downloadedName(removing)} stays in your library; it just won't play without a connection.`}
        confirmLabel="Remove"
        onConfirm={() => {
          if (removing !== null) {
            void downloadManager.remove(removing.kind, removing.id)
          }
          setRemoving(null)
        }}
        onClose={() => setRemoving(null)}
      />
      {creating && (
        <TextInputModal
          title="New playlist"
          label="Name"
          initialValue=""
          confirmLabel="Create"
          loading={createPlaylist.isPending}
          onConfirm={(name) => createPlaylist.mutate({ name, songIds: [] })}
          onClose={() => setCreating(false)}
        />
      )}
    </ScrollView>
  )
}
