import Button from '@/components/common/Button'
import ConfirmModal from '@/components/modals/ConfirmModal'
import DownloadButton from '@/components/downloads/DownloadButton'
import IconButton from '@/components/common/IconButton'
import StateView from '@/components/common/StateView'
import TextInputModal from '@/components/modals/TextInputModal'
import TrackList from '@/components/media/TrackList'
import BackButton from '@/components/library/BackButton'
import PlaylistSuggestions from '@/components/playlists/PlaylistSuggestions'
import CollectionHeader from '@/components/library/CollectionHeader'
import { usePlayer } from '@/context/playerContext'
import { playlistDownload } from '@/downloads/downloadedCollections'
import { useSongActions } from '@/context/songActionsContext'
import { collectionMeta } from '@/helpers/ui/libraryHelper'
import { useMutationDelete } from '@/helpers/mutations/useMutationDelete'
import { useMutationPost } from '@/helpers/mutations/useMutationPost'
import { QueryKeys } from '@/helpers/api/QueryKeys'
import { ApiError } from '@/helpers/api/apiError'
import { playlistQuery, playlistSuggestionsQuery } from '@/helpers/api/queryHelper'
import { useCollectionDownload } from '@/hooks/downloads/useCollectionDownload'
import { usePagePadding } from '@/hooks/ui/usePagePadding'
import { useResponsive } from '@/hooks/ui/useResponsive'
import { useSongLinks } from '@/hooks/ui/useSongLinks'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { useToggleFavourite } from '@/hooks/player/useToggleFavourite'
import { AddSongsToPlaylistRequest } from '@/interfaces/api/playlists/AddSongsToPlaylistRequest'
import { DeletePlaylistRequest } from '@/interfaces/api/playlists/DeletePlaylistRequest'
import { RenamePlaylistRequest } from '@/interfaces/api/playlists/RenamePlaylistRequest'
import { makePageStyles } from '@/styles/pageStyles'
import { useQuery } from '@tanstack/react-query'
import { useLocalSearchParams, useRouter } from 'expo-router'
import { useState } from 'react'
import { ScrollView } from 'react-native'

export default function PlaylistScreen() {
  const styles = useThemedStyles(makePageStyles)
  const router = useRouter()
  const { id } = useLocalSearchParams<{ id: string }>()
  const { isDesktop } = useResponsive()
  const padding = usePagePadding()
  const { play, currentSong } = usePlayer()
  const { openSongActions } = useSongActions()
  const toggleFavourite = useToggleFavourite()
  const { openArtist, openAlbum } = useSongLinks()
  const [renaming, setRenaming] = useState(false)
  const [deleting, setDeleting] = useState(false)
  const { data, isLoading, error, refetch } = useQuery(playlistQuery(id))
  const download = useCollectionDownload('playlist', id, data?.name ?? 'This playlist', () => (data ? playlistDownload(data, Date.now()) : null))
  // Only for playlists you can add to, and only once there's something for the suggestions to go on
  const suggestions = useQuery({ ...playlistSuggestionsQuery(id), enabled: data !== undefined && data.canEdit && data.songs.length > 0 })

  const addSuggestion = useMutationPost<AddSongsToPlaylistRequest, void>({
    url: '/api/Playlists/AddSongsToPlaylist',
    invalidateQueries: [[QueryKeys.Playlist], [QueryKeys.Playlists], [QueryKeys.PlaylistSuggestions]],
    successMessage: 'Added to playlist',
  })

  const rename = useMutationPost<RenamePlaylistRequest, void>({
    url: '/api/Playlists/RenamePlaylist',
    invalidateQueries: [[QueryKeys.Playlist], [QueryKeys.Playlists], [QueryKeys.Home]],
    successMessage: 'Playlist renamed',
    onSuccess: () => setRenaming(false),
  })

  const remove = useMutationDelete<DeletePlaylistRequest, void>({
    url: '/api/Playlists/DeletePlaylist',
    invalidateQueries: [[QueryKeys.Playlists], [QueryKeys.Home]],
    successMessage: 'Playlist deleted',
    onSuccess: () => {
      setDeleting(false)
      router.navigate({ pathname: '/library', params: { view: 'playlists' } })
    },
  })

  const source = data ? { kind: 'playlist' as const, id: data.id, name: data.name } : null
  const suggestedSongs = data?.canEdit ? suggestions.data?.songs ?? [] : []

  return (
    <ScrollView style={styles.screen} contentContainerStyle={[styles.page, !isDesktop && styles.pageCompact, padding]}>
      <BackButton />
      {isLoading && <StateView kind="loading" />}
      {error !== null && data === undefined && (
        <StateView
          kind="error"
          title={error instanceof ApiError && error.status === 404 ? 'Playlist not found' : undefined}
          message={error.message}
          onRetry={refetch}
        />
      )}
      {data !== undefined && source !== null && (
        <>
          <CollectionHeader
            kicker="PLAYLIST"
            title={data.name}
            subtitle={data.comment ?? `By ${data.ownerName}`}
            meta={collectionMeta(data.songCount, data.durationSeconds)}
            coverArtId={data.coverArtId}
            fallbackIcon="playlists"
            compact={!isDesktop}
          >
            <Button label="Play" variant="primary" icon="play" onPress={() => play(data.songs, 0, source)} disabled={data.songs.length === 0} />
            <Button label="Shuffle" icon="shuffle" onPress={() => play(data.songs, 0, source, { shuffle: true })} disabled={data.songs.length === 0} />
            {download.isSupported && data.songs.length > 0 && <DownloadButton status={download.status} onPress={download.press} />}
            {data.canEdit && <IconButton icon="edit" label="Rename playlist" onPress={() => setRenaming(true)} />}
            {data.canEdit && <IconButton icon="trash" label="Delete playlist" onPress={() => setDeleting(true)} />}
          </CollectionHeader>
          {data.songs.length === 0
            ? <StateView kind="empty" title="No songs yet" message="Use the … menu on any song to add it here." />
            : (
              <TrackList
                songs={data.songs}
                currentSongId={currentSong?.id ?? null}
                showCover
                showAlbum
                onPlay={(index) => play(data.songs, index, source)}
                onToggleFavourite={toggleFavourite}
                onOpenArtist={openArtist}
                onOpenAlbum={openAlbum}
                onMore={(song, index, anchor) => openSongActions({ song, anchor, playlist: data.canEdit ? { id: data.id, songIndex: index } : undefined })}
              />
            )}
          {suggestedSongs.length > 0 && (
            <PlaylistSuggestions
              songs={suggestedSongs}
              currentSongId={currentSong?.id ?? null}
              addingSongId={addSuggestion.isPending ? addSuggestion.variables.songIds[0] ?? null : null}
              onPlay={(index) => play(suggestedSongs, index, { kind: 'suggestions', id: data.id, name: `Songs that fit ${data.name}` })}
              onAdd={(song) => addSuggestion.mutate({ playlistId: data.id, songIds: [song.id] })}
              onToggleFavourite={toggleFavourite}
              onOpenArtist={openArtist}
              onOpenAlbum={openAlbum}
              onMore={(song, anchor) => openSongActions({ song, anchor })}
            />
          )}
          {renaming && (
            <TextInputModal
              title="Rename playlist"
              label="Name"
              initialValue={data.name}
              confirmLabel="Save"
              loading={rename.isPending}
              onConfirm={(name) => rename.mutate({ playlistId: data.id, name })}
              onClose={() => setRenaming(false)}
            />
          )}
          <ConfirmModal
            visible={deleting}
            title="Delete playlist?"
            message={`"${data.name}" will be deleted from Navidrome for good. The songs stay in your library.`}
            confirmLabel="Delete"
            loading={remove.isPending}
            onConfirm={() => remove.mutate({ playlistId: data.id })}
            onClose={() => setDeleting(false)}
          />
          <ConfirmModal {...download.confirm} />
        </>
      )}
    </ScrollView>
  )
}
