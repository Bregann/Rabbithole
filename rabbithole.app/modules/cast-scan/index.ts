import { requireOptionalNativeModule } from 'expo'

interface CastScanModule {
  /** Starts an active scan for Cast devices; the devices show up through react-native-google-cast's DiscoveryManager */
  start: () => Promise<void>
  stop: () => Promise<void>
}

/** Null in a build made before this module was added (or on the web) */
export const castScan = requireOptionalNativeModule<CastScanModule>('CastScan')
