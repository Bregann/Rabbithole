/** Where the app keeps the data it last loaded, so it can show it straight away on the next start (helpers/api/queryPersister) */
export interface QueryCacheStorage {
  getItem: (_key: string) => Promise<string | null>
  setItem: (_key: string, _value: string) => Promise<void>
  removeItem: (_key: string) => Promise<void>
}
