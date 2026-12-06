import { chromecastProvider } from '@/cast/chromecast/native/chromecastProvider'
import { dlnaProvider } from '@/cast/dlna/dlnaProvider'
import { sonosProvider } from '@/cast/sonos/sonosProvider'
import { CastProvider } from '@/interfaces/cast/CastProvider'

/** Android: Chromecast through the Google Cast SDK; Sonos and DLNA through the native SSDP module */
export const castProviders: CastProvider[] = [chromecastProvider, sonosProvider, dlnaProvider]
