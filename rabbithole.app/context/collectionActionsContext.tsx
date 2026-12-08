import CollectionActionsModal from '@/components/menus/CollectionActionsModal'
import { usePlayer } from '@/context/playerContext'
import { useSongActions } from '@/context/songActionsContext'
import { CollectionSongs, fetchCollectionSongs } from '@/helpers/api/collectionSongs'
import { notificationHelper } from '@/helpers/ui/notificationHelper'
import { useNotForMe } from '@/hooks/feedback/useNotForMe'
import { useStartRadio } from '@/hooks/player/useStartRadio'
import { CollectionRef } from '@/interfaces/CollectionRef'
import { useQueryClient } from '@tanstack/react-query'
import { useRouter } from 'expo-router'
import { ReactNode, createContext, useContext, useMemo, useState } from 'react'

interface CollectionActionsContextType {
  openCollectionActions: (_collection: CollectionRef) => void
}

interface CollectionActionsProviderProps {
  children: ReactNode
}

const CollectionActionsContext = createContext<CollectionActionsContextType | undefined>(undefined)

/**
 * The right-click / long-press menu on any album, playlist or artist: play, shuffle, queue or add to a playlist
 * without opening it. The songs are fetched when an action is picked.
 */
export function CollectionActionsProvider({ children }: CollectionActionsProviderProps) {
  const router = useRouter()
  const queryClient = useQueryClient()
  const { play, addNext, addToEnd } = usePlayer()
  const { openAddToPlaylist } = useSongActions()
  const startRadio = useStartRadio()
  const { notForMeArtist } = useNotForMe()
  const [target, setTarget] = useState<CollectionRef | null>(null)

  const value = useMemo<CollectionActionsContextType>(() => ({ openCollectionActions: setTarget }), [])

  const close = () => setTarget(null)

  /** Closes the menu straight away, then runs the action once the songs have loaded */
  const withSongs = (collection: CollectionRef, action: (_loaded: CollectionSongs) => void) => {
    close()
    fetchCollectionSongs(queryClient, collection)
      .then((loaded) => {
        if (loaded.songs.length === 0) {
          notificationHelper.error(`${collection.name} has no songs`)
          return
        }

        action(loaded)
      })
      .catch((error: unknown) => notificationHelper.error(error instanceof Error ? error.message : 'Something went wrong'))
  }

  return (
    <CollectionActionsContext.Provider value={value}>
      {children}
      {target !== null && (
        <CollectionActionsModal
          collection={target}
          onPlay={() => withSongs(target, ({ songs, source }) => play(songs, 0, source))}
          onShuffle={() => withSongs(target, ({ songs, source }) => play(songs, Math.floor(Math.random() * songs.length), source, { shuffle: true }))}
          onPlayNext={() => withSongs(target, ({ songs }) => {
            addNext(songs)
            notificationHelper.success('Playing next')
          })}
          onAddToQueue={() => withSongs(target, ({ songs }) => {
            addToEnd(songs)
            notificationHelper.success('Added to queue')
          })}
          onAddToPlaylist={() => withSongs(target, ({ songs }) => openAddToPlaylist(songs))}
          onStartRadio={() => {
            close()
            if (target.kind !== 'playlist') {
              startRadio({ kind: target.kind, id: target.id })
            }
          }}
          onGoToRadio={() => {
            close()
            if (target.kind !== 'playlist') {
              router.push({ pathname: '/radio/[kind]/[id]', params: { kind: target.kind, id: target.id } })
            }
          }}
          onGoToArtist={() => {
            close()
            if (target.artistId) {
              router.push({ pathname: '/artist/[id]', params: { id: target.artistId } })
            }
          }}
          onNotForMe={() => {
            close()
            if (target.kind === 'artist') {
              notForMeArtist(target.id)
            }
          }}
          onClose={close}
        />
      )}
    </CollectionActionsContext.Provider>
  )
}

export function useCollectionActions(): CollectionActionsContextType {
  const context = useContext(CollectionActionsContext)

  if (!context) {
    throw new Error('useCollectionActions must be used within CollectionActionsProvider')
  }

  return context
}
