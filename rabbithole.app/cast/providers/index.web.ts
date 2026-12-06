import { desktopChromecastProvider } from '@/cast/chromecast/desktop/desktopChromecastProvider'
import { webChromecastProvider } from '@/cast/chromecast/web/webChromecastProvider'
import { dlnaProvider } from '@/cast/dlna/dlnaProvider'
import { sonosProvider } from '@/cast/sonos/sonosProvider'
import { CastProvider } from '@/interfaces/cast/CastProvider'

/**
 * The desktop app: Chromecast, Sonos and DLNA through its bridge. Chrome: Chromecast through Google's Cast SDK.
 * Other browsers can't reach speakers.
 */
export const castProviders: CastProvider[] = [desktopChromecastProvider, webChromecastProvider, sonosProvider, dlnaProvider]
