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

  switch (collection.kind) {
    case 'album':
      return { songs: (await fetchQueryData(queryClient, albumQuery(collection.id))).songs, source }
    case 'playlist':
      return { songs: (await fetchQueryData(queryClient, playlistQuery(collection.id))).songs, source }
    case 'artist':
      return { songs: (await fetchQueryData(queryClient, artistQuery(collection.id))).popularSongs, source }
  }
}
