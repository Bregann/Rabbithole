import { castTokenOf, didlFor } from '@/cast/upnp/didl'
import { avTransport } from '@/cast/upnp/avTransport'
import { createCommandQueue } from '@/cast/upnp/commandQueue'
import { createStateReporter, itemIdOf, SPEAKER_ERROR } from '@/cast/engineState'
import { startPolling } from '@/cast/upnp/upnpPolling'
import { fetchCastLinks } from '@/helpers/api/castLinks'
import { AudioEngineEvents, AudioEngineLoop, AudioEngineTrack } from '@/interfaces/AudioEngine'
import { CastSessionEngine } from '@/interfaces/cast/CastProvider'
import { LocalNetwork } from '@/interfaces/cast/LocalNetwork'

interface Loaded {
  id: string
  key: string
  token: string
}

/**
 * Plays through a DLNA / UPnP renderer (TVs, AV receivers, network streamers). Renderers hold one song, plus the
 * next one where they support SetNextAVTransportURI, so they run on to it without a gap and the app follows.
 * Otherwise, when a song ends the app loads the next. Renderers don't push their state, so it's polled.
 */
export function createDlnaEngine(network: LocalNetwork, controlUrl: string, onLost: () => void): CastSessionEngine {
  const transport = avTransport(network, controlUrl)
  let events: AudioEngineEvents | null = null
  let loop: AudioEngineLoop = 'none'
  /** The current song and the one after it */
  let wanted: AudioEngineTrack[] = []
  let current: Loaded | null = null
  let next: Loaded | null = null
  let supportsNext = true
  let position = 0
  let duration = 0
  let wantsToPlay = false
  /** Set once the current song has actually played, so a STOPPED before it starts isn't taken as its end */
  let hasPlayed = false
  let endReported = false

  const queue = createCommandQueue(() => events?.onError(SPEAKER_ERROR))
  const reportState = createStateReporter(() => events)

  const sync = async () => {
    const [first, second] = wanted

    if (first === undefined) {
      return
    }

    const following = loop === 'one' ? undefined : second
    const songs = following !== undefined ? [first, following] : [first]
    const links = await fetchCastLinks(songs.map((track) => ({ songId: track.songId, coverArtId: track.coverArtId })), first.quality)

    if (current?.id !== itemIdOf(first)) {
      await transport.setUri(links[0].streamUrl, didlFor(first, links[0]))
      current = { id: itemIdOf(first), key: first.key, token: castTokenOf(links[0].streamUrl) }
      next = null
      hasPlayed = false
      endReported = false
      position = 0

      if (wantsToPlay) {
        await transport.play()
      }
    }

    if (!supportsNext) {
      return
    }

    if (following === undefined) {
      if (next !== null) {
        await transport.setNextUri('', '').catch(() => {})
        next = null
      }

      return
    }

    if (next?.id !== itemIdOf(following)) {
      try {
        await transport.setNextUri(links[1].streamUrl, didlFor(following, links[1]))
        next = { id: itemIdOf(following), key: following.key, token: castTokenOf(links[1].streamUrl) }
      } catch {
        // Not every renderer can queue the next song; the app loads it when this one ends instead
        supportsNext = false
        next = null
      }
    }
  }

  const poll = async () => {
    const info = await transport.getTransportInfo()
    const where = await transport.getPositionInfo()

    if (current === null) {
      return
    }

    // The renderer moved on to the song it had queued
    if (next !== null && castTokenOf(where.trackUri) === next.token) {
      current = next
      next = null
      hasPlayed = false
      endReported = false
      events?.onTrackChange(current.key)
    }

    position = where.positionSeconds
    duration = where.durationSeconds > 0 ? where.durationSeconds : wanted[0]?.durationSeconds ?? 0
    events?.onProgress(position, duration)

    reportState(info.state === 'PLAYING', info.state === 'TRANSITIONING', wantsToPlay)

    if (info.state === 'PLAYING') {
      hasPlayed = true
    }

    if (info.status === 'ERROR_OCCURRED') {
      events?.onError(SPEAKER_ERROR)
    }

    // The song finished and nothing was queued after it (or the renderer can't queue)
    if (info.state === 'STOPPED' && hasPlayed && wantsToPlay && !endReported) {
      endReported = true

      if (loop === 'one') {
        hasPlayed = false
        endReported = false
        queue.run(async () => {
          await transport.seek(0)
          await transport.play()
        })
      } else {
        events?.onEnded()
      }
    }
  }

  const stopPolling = startPolling(poll, onLost)

  return {
    setEvents: (newEvents) => {
      events = newEvents
    },
    setTracks: (tracks, currentIndex) => {
      wanted = tracks.slice(Math.max(0, currentIndex), Math.max(0, currentIndex) + 2)
      queue.run(sync)
    },
    setLoop: (newLoop) => {
      loop = newLoop
      queue.run(sync)
    },
    play: () => {
      wantsToPlay = true
      queue.run(() => transport.play())
    },
    pause: () => {
      wantsToPlay = false
      queue.run(() => transport.pause())
    },
    seek: (seconds) => {
      position = seconds
      queue.run(() => transport.seek(seconds))
    },
    // The renderer's own volume (its remote), not the app's volume for this device
    setVolume: () => {},
    setRate: () => {},
    stop: () => {
      wanted = []
      current = null
      next = null
      wantsToPlay = false
      queue.run(() => transport.stop())
    },
    dispose: () => {
      events = null
      stopPolling()
    },
  }
}
