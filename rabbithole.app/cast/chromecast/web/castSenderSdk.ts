/**
 * Google's Cast sender SDK for Chrome, loaded on demand. Only the few parts the app uses are typed here (the
 * full types would be another dependency). Values are the Cast protocol's, e.g. playerState 'PLAYING'.
 */

const SDK_URL = 'https://www.gstatic.com/cv/js/sender/v1/cast_sender.js?loadCastFramework=1'
const LOAD_TIMEOUT_MS = 15000

type Callback<T = void> = (_value: T) => void

export interface ChromeCastMediaItem {
  itemId: number
  customData?: Record<string, unknown> | null
  media?: { duration?: number | null, customData?: Record<string, unknown> | null } | null
}

export interface ChromeCastMedia {
  playerState: string
  idleReason: string | null
  currentItemId: number | null
  items: ChromeCastMediaItem[] | null
  media: { duration?: number | null } | null
  getEstimatedTime: () => number
  addUpdateListener: (_listener: Callback<boolean>) => void
  removeUpdateListener: (_listener: Callback<boolean>) => void
  play: (_request: null, _success: Callback, _error: Callback<unknown>) => void
  pause: (_request: null, _success: Callback, _error: Callback<unknown>) => void
  stop: (_request: null, _success: Callback, _error: Callback<unknown>) => void
  seek: (_request: unknown, _success: Callback, _error: Callback<unknown>) => void
  queueInsertItems: (_request: unknown, _success: Callback, _error: Callback<unknown>) => void
}

export interface ChromeCastSession {
  getCastDevice: () => { friendlyName: string, capabilities?: string[] }
  getMediaSession: () => ChromeCastMedia | null
  loadMedia: (_request: unknown) => Promise<unknown>
  endSession: (_stopCasting: boolean) => void
  addEventListener: (_type: string, _listener: Callback<{ mediaSession?: ChromeCastMedia }>) => void
  removeEventListener: (_type: string, _listener: Callback<{ mediaSession?: ChromeCastMedia }>) => void
}

export interface ChromeCastContext {
  setOptions: (_options: Record<string, unknown>) => void
  getCastState: () => string
  getCurrentSession: () => ChromeCastSession | null
  requestSession: () => Promise<unknown>
  endCurrentSession: (_stopCasting: boolean) => void
  addEventListener: (_type: string, _listener: Callback<{ sessionState?: string, castState?: string }>) => void
}

/** The constructors and enums of chrome.cast and cast.framework that the app uses */
// eslint-disable-next-line @typescript-eslint/no-explicit-any
export type ChromeCastNamespace = any

export interface CastSenderSdk {
  context: ChromeCastContext
  chrome: ChromeCastNamespace
  framework: ChromeCastNamespace
}

interface CastWindow {
  __onGCastApiAvailable?: (_available: boolean) => void
  chrome?: { cast?: ChromeCastNamespace }
  cast?: { framework?: ChromeCastNamespace }
}

let loading: Promise<CastSenderSdk | null> | null = null

/** The SDK, set up for the Default Media Receiver; null where it can't run (not Chrome, offline) */
export function loadCastSenderSdk(receiverAppId: string): Promise<CastSenderSdk | null> {
  loading ??= new Promise((resolve) => {
    const castWindow = window as unknown as CastWindow
    const timer = setTimeout(() => resolve(null), LOAD_TIMEOUT_MS)

    castWindow.__onGCastApiAvailable = (available) => {
      clearTimeout(timer)
      const framework = castWindow.cast?.framework
      const chrome = castWindow.chrome?.cast

      if (!available || framework === undefined || chrome === undefined) {
        resolve(null)
        return
      }

      const context: ChromeCastContext = framework.CastContext.getInstance()
      context.setOptions({ receiverApplicationId: receiverAppId, autoJoinPolicy: chrome.AutoJoinPolicy.ORIGIN_SCOPED })
      resolve({ context, chrome, framework })
    }

    const script = document.createElement('script')
    script.src = SDK_URL
    script.async = true
    script.onerror = () => {
      clearTimeout(timer)
      resolve(null)
    }
    document.head.appendChild(script)
  })

  return loading
}

/** The Cast SDK works in Chrome itself (not other Chromium browsers' casting, nor Electron) on a secure page */
export function canUseCastSenderSdk(): boolean {
  if (typeof window === 'undefined' || !window.isSecureContext) {
    return false
  }

  const brands = (navigator as { userAgentData?: { brands?: { brand: string }[] } }).userAgentData?.brands ?? []
  return brands.some((brand) => brand.brand === 'Google Chrome') && !/Electron/i.test(navigator.userAgent)
}
