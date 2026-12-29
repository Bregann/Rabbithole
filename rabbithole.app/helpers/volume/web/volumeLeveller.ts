import { VolumeLeveller } from '@/interfaces/player/VolumeLeveller'
import { gainFactor } from '@/player/songGain'

/**
 * Turning a song down is just a lower volume. Turning it up isn't something a browser's audio element can do, so a song
 * that needs it goes through Web Audio: a gain, then a limiter that keeps its peaks from distorting. Once an element
 * is connected it stays connected, so songs that don't need turning up never are.
 */

// Only the loudest peaks are held down
const LIMITER = { threshold: -3, knee: 0, ratio: 20, attack: 0.002, release: 0.2 }
/** Browsers turn a compressor's output back up by this much of what it takes off a full-scale peak; undone after it */
const MAKE_UP_SHARE = 0.6
const LIMITER_TRIM_DB = MAKE_UP_SHARE * (LIMITER.threshold - LIMITER.threshold / LIMITER.ratio)

let context: AudioContext | null = null
let limiter: AudioNode | null = null
const boosters = new WeakMap<HTMLMediaElement, GainNode>()
let lastBooster: GainNode | null = null

/** The element playing now. expo-audio keeps it to itself, and makes a new one for every song */
const currentMedia = (playlist: object) => (playlist as { _currentMedia?: HTMLMediaElement | null })._currentMedia ?? null

/** Safari on an iPhone or iPad stops Web Audio when the screen locks, so songs are never turned up there */
const canBoost = () => typeof AudioContext !== 'undefined'
  && !/iPad|iPhone|iPod/.test(navigator.userAgent)
  && !(navigator.userAgent.includes('Macintosh') && navigator.maxTouchPoints > 1)

/** Null until the browser lets it run, as an element connected before then would be silent. Then `whenReady` is called */
const runningContext = (whenReady: () => void) => {
  if (context === null) {
    const created = new AudioContext({ latencyHint: 'playback' })
    const compressor = created.createDynamicsCompressor()
    const trim = created.createGain()
    compressor.threshold.value = LIMITER.threshold
    compressor.knee.value = LIMITER.knee
    compressor.ratio.value = LIMITER.ratio
    compressor.attack.value = LIMITER.attack
    compressor.release.value = LIMITER.release
    trim.gain.value = gainFactor(LIMITER_TRIM_DB)
    compressor.connect(trim).connect(created.destination)
    context = created
    limiter = compressor
  }

  if (context.state === 'running') {
    return context
  }

  context.resume().then(whenReady).catch(() => {})
  return null
}

const connectBooster = (media: HTMLMediaElement, audioContext: AudioContext): GainNode => {
  const booster = audioContext.createGain()
  audioContext.createMediaElementSource(media).connect(booster).connect(limiter!)
  boosters.set(media, booster)

  // The last song's element has been thrown away
  lastBooster?.disconnect()
  lastBooster = booster
  return booster
}

/** What was last asked for, so a browser that starts Web Audio late picks up where things are by then */
let latest: (() => void) | null = null

export const volumeLeveller: VolumeLeveller = {
  apply: (playlist, gains, volume) => {
    const run = () => {
      const media = currentMedia(playlist)
      const url = playlist.sources?.[playlist.currentIndex]?.uri
      const gainDb = url === undefined ? 0 : gains[url] ?? 0
      playlist.volume = volume * gainFactor(Math.min(0, gainDb))

      if (media === null) {
        return
      }

      const existing = boosters.get(media)

      if (existing !== undefined) {
        existing.gain.value = gainFactor(Math.max(0, gainDb))
        // The browser can pause Web Audio by itself (a new output device, the laptop sleeping)
        runningContext(() => {})
        return
      }

      if (gainDb > 0 && canBoost()) {
        const audioContext = runningContext(() => latest?.())

        if (audioContext !== null) {
          connectBooster(media, audioContext).gain.value = gainFactor(gainDb)
        }
      }
    }

    latest = run
    run()
  },
}
