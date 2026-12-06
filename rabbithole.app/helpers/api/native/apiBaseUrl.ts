import Constants from 'expo-constants'
import { TurboModule, TurboModuleRegistry } from 'react-native'

interface SourceCodeSpec extends TurboModule {
  getConstants: () => { scriptURL: string | null }
}

const DEV_API_PORT = 5070

/**
 * A development build loads its JavaScript from Metro, which runs on the same PC as the API, so the API is on the
 * bundle's host. (expoConfig.hostUri isn't set in a development build, so it can't be used.)
 * Loaded through `adb reverse` the host is localhost, which then needs `adb reverse tcp:5070 tcp:5070` too.
 */
const devApiUrl = (): string => {
  const scriptUrl = TurboModuleRegistry.get<SourceCodeSpec>('SourceCode')?.getConstants().scriptURL ?? null
  const host = scriptUrl?.match(/^https?:\/\/([^/:]+)/)?.[1] ?? 'localhost'
  return `http://${host}:${DEV_API_PORT}`
}

export const apiBaseUrl: string = __DEV__
  ? devApiUrl()
  : Constants.expoConfig?.extra?.ApiUrl ?? 'https://rabbitholeapi.bregan.me'
