/** Small per-device key/value store for preferences such as the theme. Not for secrets on web. */
export interface PreferenceStorage {
  getItem: (_key: string) => Promise<string | null>
  setItem: (_key: string, _value: string) => Promise<void>
}
