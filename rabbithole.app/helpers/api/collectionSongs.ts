import { downloadedSongs } from '@/downloads/downloadedCollections'
import { downloadManager } from '@/downloads/downloadManager'
import { albumQuery, artistQuery, fetchQueryData, playlistQuery } from '@/helpers/api/queryHelper'
import { SongItem } from '@/interfaces/api/shared/SongItem'
import { CollectionRef } from '@/interfaces/CollectionRef'
import { PlaySource } from '@/interfaces/player/PlaySource'
import { QueryClient } from '@tanstack/react-query'

export interface CollectionSongs {
  songs: SongItem[]
  source: PlaySource
}

/**
 * The songs an album, playlist or artist plays (an artist plays its popular songs, as its page does).
 * Uses the detail pages' queries, so a page already opened isn't fetched again and vice versa.
 */
export async function fetchCollectionSongs(queryClient: QueryClient, collection: CollectionRef): Promise<CollectionSongs> {
  const source: PlaySource = { kind: collection.kind, id: collection.id, name: collection.name }

  try {
    return { songs: await fetchSongs(queryClient, collection), source }
  } catch (error) {
    // Without a connection, a downloaded album or playlist still plays
    const downloaded = collection.kind === 'artist' ? null : downloadManager.getCollection(collection.kind, collection.id)

    if (downloaded === null) {
      throw error
    }

    return { songs: downloadedSongs(downloaded), source }
  }
}

const fetchSongs = async (queryClient: QueryClient, collection: CollectionRef): Promise<SongItem[]> => {
  switch (collection.kind) {
    case 'album':
      return (await fetchQueryData(queryClient, albumQuery(collection.id))).songs
    case 'playlist':
      return (await fetchQueryData(queryClient, playlistQuery(collection.id))).songs
    case 'artist':
      return (await fetchQueryData(queryClient, artistQuery(collection.id))).popularSongs
  }
}
