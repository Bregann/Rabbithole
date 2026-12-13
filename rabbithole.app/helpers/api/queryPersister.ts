import { QueryKeys } from '@/helpers/api/QueryKeys'
import { queryCacheStorage } from '@/helpers/storage'
import { createAsyncStoragePersister } from '@tanstack/query-async-storage-persister'
import { PersistQueryClientProviderProps, removeOldestQuery } from '@tanstack/react-query-persist-client'

/**
 * What's kept between starts: the pages people open first. Home especially waits on several Navidrome calls, so the
 * app shows what it had last time straight away and refreshes it in the background. Nothing live (the play queue,
 * downloads in progress) and nothing per-search
 */
const SAVED_QUERIES = new Set<string>([
  QueryKeys.Home,
  QueryKeys.Discover,
  QueryKeys.Playlists,
  QueryKeys.Playlist,
  QueryKeys.Albums,
  QueryKeys.Album,
  QueryKeys.Artists,
  QueryKeys.Artist,
  QueryKeys.LikedSongs,
  QueryKeys.Genres,
  QueryKeys.Years,
])

const persister = createAsyncStoragePersister({
  storage: queryCacheStorage,
  key: 'rabbithole-query-cache',
  throttleTime: 2000,
  // Too big for the storage (the web allows a few MB): drop the oldest page and try again
  retry: removeOldestQuery,
})

/** How long a query stays in memory unused; it's saved until then, so it must cover the gap between starts */
export const SAVED_QUERY_GC_TIME = 24 * 60 * 60 * 1000

export const queryPersistOptions: PersistQueryClientProviderProps['persistOptions'] = {
  persister,
  maxAge: 7 * 24 * 60 * 60 * 1000,
  // A new build may change what the API returns, so data saved by an older build is dropped rather than shown
  // (the web image and the Android release set this to the commit)
  buster: process.env.EXPO_PUBLIC_BUILD_ID ?? 'dev',
  dehydrateOptions: {
    shouldDehydrateQuery: (query) => query.state.status === 'success' && SAVED_QUERIES.has(String(query.queryKey[0])),
  },
}

/** Forgets the saved data, on sign out, so the next person to sign in doesn't see it */
export const clearSavedQueries = () => persister.removeClient()
