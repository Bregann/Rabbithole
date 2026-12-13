import SongActionsModal from '@/components/menus/SongActionsModal'
import AddToPlaylistModal from '@/components/playlists/AddToPlaylistModal'
import { usePlayer } from '@/context/playerContext'
import { useMutationPost } from '@/helpers/mutations/useMutationPost'
import { useNotForMe } from '@/hooks/feedback/useNotForMe'
import { useStartRadio } from '@/hooks/player/useStartRadio'
import { notificationHelper } from '@/helpers/ui/notificationHelper'
import { QueryKeys } from '@/helpers/api/QueryKeys'
import { playlistsQuery } from '@/helpers/api/queryHelper'
import { AddSongsToPlaylistRequest } from '@/interfaces/api/playlists/AddSongsToPlaylistRequest'
import { CreatePlaylistDto } from '@/interfaces/api/playlists/CreatePlaylistDto'
import { CreatePlaylistRequest } from '@/interfaces/api/playlists/CreatePlaylistRequest'
import { GetPlaylistsDto } from '@/interfaces/api/playlists/GetPlaylistsDto'
import { RemoveSongFromPlaylistRequest } from '@/interfaces/api/playlists/RemoveSongFromPlaylistRequest'
import { SongItem } from '@/interfaces/api/shared/SongItem'
import { MenuAnchor } from '@/interfaces/MenuAnchor'
import { useQuery } from '@tanstack/react-query'
import { useRouter } from 'expo-router'
import { createContext, useContext, useMemo, useState } from 'react'

interface SongActionsTarget {
  song: SongItem
  /** Set when the song was opened from a playlist the user can edit */
  playlist?: { id: string, songIndex: number }
  /** Right-click position: the desktop opens the actions as a small menu there */
  anchor?: MenuAnchor | null
  /** Set when the song was opened from the queue: offers "Remove from queue" */
  queueIndex?: number
}

interface SongActionsContextType {
  openSongActions: (_target: SongActionsTarget) => void
  openAddToPlaylist: (_songs: SongItem[]) => void
}

interface SongActionsProviderProps {
  children: React.ReactNode
}

const SongActionsContext = createContext<SongActionsContextType | undefined>(undefined)

/** The "..." menu on any song, and the add-to-playlist picker, shared by every screen */
export function SongActionsProvider({ children }: SongActionsProviderProps) {
  const router = useRouter()
  const { addNext, addToEnd, removeAt } = usePlayer()
  const startRadio = useStartRadio()
  const { notForMeSong } = useNotForMe()
  const [target, setTarget] = useState<SongActionsTarget | null>(null)
  const [adding, setAdding] = useState<SongItem[] | null>(null)

  // The picker's playlists, loaded once it opens
  const playlists = useQuery({ ...playlistsQuery(), enabled: adding !== null })

  const addSongs = useMutationPost<AddSongsToPlaylistRequest, void>({
    url: '/api/Playlists/AddSongsToPlaylist',
    invalidateQueries: [[QueryKeys.Playlist], [QueryKeys.Playlists], [QueryKeys.PlaylistSuggestions]],
    successMessage: 'Added to playlist',
    onSuccess: () => setAdding(null),
  })

  const createPlaylist = useMutationPost<CreatePlaylistRequest, CreatePlaylistDto>({
    url: '/api/Playlists/CreatePlaylist',
    invalidateQueries: [[QueryKeys.Playlists]],
    successMessage: 'Playlist created',
    onSuccess: () => setAdding(null),
  })

  const removeSong = useMutationPost<RemoveSongFromPlaylistRequest, void>({
    url: '/api/Playlists/RemoveSongFromPlaylist',
    invalidateQueries: [[QueryKeys.Playlist], [QueryKeys.Playlists], [QueryKeys.PlaylistSuggestions]],
    successMessage: 'Removed from playlist',
  })

  const value = useMemo<SongActionsContextType>(() => ({
    openSongActions: setTarget,
    openAddToPlaylist: setAdding,
  }), [])

  const close = () => setTarget(null)

  return (
    <SongActionsContext.Provider value={value}>
      {children}
      {target !== null && (
        <SongActionsModal
          song={target.song}
          anchor={target.anchor ?? null}
          canRemoveFromPlaylist={target.playlist !== undefined}
          canRemoveFromQueue={target.queueIndex !== undefined}
          onPlayNext={() => {
            addNext([target.song])
            notificationHelper.success('Playing next')
            close()
          }}
          onAddToQueue={() => {
            addToEnd([target.song])
            notificationHelper.success('Added to queue')
            close()
          }}
          onAddToPlaylist={() => {
            setAdding([target.song])
            close()
          }}
          onStartRadio={() => {
            close()
            startRadio({ kind: 'song', id: target.song.id })
          }}
          onGoToRadio={() => {
            close()
            router.push({ pathname: '/radio/[kind]/[id]', params: { kind: 'song', id: target.song.id } })
          }}
          onGoToAlbum={() => {
            close()
            if (target.song.albumId !== null) {
              router.push({ pathname: '/album/[id]', params: { id: target.song.albumId } })
            }
          }}
          onGoToArtist={() => {
            close()
            if (target.song.artistId !== null) {
              router.push({ pathname: '/artist/[id]', params: { id: target.song.artistId } })
            }
          }}
          onGoToPodcast={() => {
            close()
            if (target.song.podcastId !== null) {
              router.push({ pathname: '/podcast/[id]', params: { id: String(target.song.podcastId) } })
            }
          }}
          onGoToAudiobook={() => {
            close()
            if (target.song.audiobookId !== null) {
              router.push({ pathname: '/audiobook/[id]', params: { id: String(target.song.audiobookId) } })
            }
          }}
          onRemoveFromPlaylist={() => {
            if (target.playlist !== undefined) {
              removeSong.mutate({ playlistId: target.playlist.id, songIndex: target.playlist.songIndex })
            }
            close()
          }}
          onRemoveFromQueue={() => {
            if (target.queueIndex !== undefined) {
              removeAt(target.queueIndex)
            }
            close()
          }}
          onNotForMe={() => {
            close()
            notForMeSong(target.song)
          }}
          onClose={close}
        />
      )}
      {adding !== null && (
        <AddToPlaylistModal
          songCount={adding.length}
          playlists={playlists.data?.playlists}
          busy={addSongs.isPending || createPlaylist.isPending}
          onPick={(playlistId) => addSongs.mutate({ playlistId, songIds: adding.map((song) => song.id) })}
          onCreate={(name) => createPlaylist.mutate({ name, songIds: adding.map((song) => song.id) })}
          onClose={() => setAdding(null)}
        />
      )}
    </SongActionsContext.Provider>
  )
}

export function useSongActions(): SongActionsContextType {
  const context = useContext(SongActionsContext)

  if (!context) {
    throw new Error('useSongActions must be used within SongActionsProvider')
  }

  return context
}
