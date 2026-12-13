import { castTokenOf, didlFor } from '@/cast/upnp/didl'
import { avTransport } from '@/cast/upnp/avTransport'
import { createCommandQueue } from '@/cast/upnp/commandQueue'
import { createStateReporter, itemIdOf, SPEAKER_ERROR } from '@/cast/engineState'
import { startPolling } from '@/cast/upnp/upnpPolling'
import { fetchCastLinks } from '@/helpers/api/castLinks'
import { AudioEngineEvents, AudioEngineLoop, AudioEngineTrack } from '@/interfaces/AudioEngine'
import { CastSessionEngine } from '@/interfaces/cast/CastProvider'
import { LocalNetwork } from '@/interfaces/cast/LocalNetwork'

export interface SonosCoordinator {
  /** The group coordinator's AVTransport control URL: a group is always controlled through its coordinator */
  avTransportUrl: string
  /** Its player id (RINCON_...), which names its queue */
  playerId: string
}

const PLAY_MODES: Record<AudioEngineLoop, string> = { none: 'NORMAL', one: 'REPEAT_ONE', all: 'REPEAT_ALL' }

/**
 * Plays through a Sonos speaker or group, using the speaker's own queue: the current song and the ones after it,
 * so it carries on by itself with the phone asleep. As with Chromecast, songs added at the end are appended without
 * interrupting; any other change refills the queue at the current position. Sonos doesn't push its state to a
 * client without an event server, so it's polled.
 */
export function createSonosEngine(network: LocalNetwork, coordinator: SonosCoordinator, onLost: () => void): CastSessionEngine {
  const transport = avTransport(network, coordinator.avTransportUrl)
  let events: AudioEngineEvents | null = null
  let loop: AudioEngineLoop = 'none'
  /** The current song first, then the ones after it */
  let wanted: AudioEngineTrack[] = []
  /** The speaker's queue as we filled it: item ids, entry keys and link tokens, by track number - 1 */
  let queued: { id: string, key: string, token: string }[] = []
  /** 1-based, from the speaker's last position report (or what we just started) */
  let currentTrack: number | null = null
  let reportedKey: string | null = null
  let position = 0
  let wantsToPlay = false
  let hasPlayed = false
  let endReported = false

  const queue = createCommandQueue(() => events?.onError(SPEAKER_ERROR))
  const reportState = createStateReporter(() => events)

  const enqueue = async (tracks: AudioEngineTrack[]) => {
    const links = await fetchCastLinks(tracks.map((track) => ({ songId: track.songId, coverArtId: track.coverArtId })), tracks[0].quality)

    for (const [i, track] of tracks.entries()) {
      await transport.call('AddURIToQueue', {
        EnqueuedURI: links[i].streamUrl,
        EnqueuedURIMetaData: didlFor(track, links[i]),
        DesiredFirstTrackNumberEnqueued: 0,
        EnqueueAsNext: 0,
      })
      queued.push({ id: itemIdOf(track), key: track.key, token: castTokenOf(links[i].streamUrl) })
    }
  }

  const refill = async (startSeconds: number) => {
    await transport.call('RemoveAllTracksFromQueue')
    queued = []
    await enqueue(wanted)
    await transport.setUri(`x-rincon-queue:${coordinator.playerId}#0`, '')
    await transport.seekToTrack(1)

    if (startSeconds > 0) {
      await transport.seek(startSeconds)
    }

    await transport.call('SetPlayMode', { NewPlayMode: PLAY_MODES[loop] }).catch(() => {})
    currentTrack = 1
    hasPlayed = false
    endReported = false

    if (wantsToPlay) {
      await transport.play()
    }
  }

  const sync = async () => {
    if (wanted.length === 0) {
      return
    }

    const wantedIds = wanted.map(itemIdOf)
    const ahead = currentTrack === null ? [] : queued.slice(currentTrack - 1).map((item) => item.id)
    const sameSong = ahead[0] === wantedIds[0]
    const onlyAppended = sameSong && ahead.length <= wantedIds.length && ahead.every((id, i) => id === wantedIds[i])

    if (onlyAppended) {
      if (ahead.length < wantedIds.length) {
        await enqueue(wanted.slice(ahead.length))
      }

      return
    }

    await refill(sameSong ? position : 0)
  }

  const poll = async () => {
    const info = await transport.getTransportInfo()
    const where = await transport.getPositionInfo()

    if (queued.length === 0) {
      return
    }

    // Prefer the track's link (the queue could have been changed from the Sonos app); fall back to its number
    const token = castTokenOf(where.trackUri)
    const byToken = queued.findIndex((item) => item.token === token)
    const index = byToken >= 0 ? byToken : where.track - 1
    const item = queued[index]

    if (item === undefined) {
      return
    }

    if (index + 1 !== currentTrack) {
      currentTrack = index + 1
      hasPlayed = false
      endReported = false
    }

    if (item.key !== reportedKey) {
      reportedKey = item.key
      events?.onTrackChange(item.key)
    }

    position = where.positionSeconds
    events?.onProgress(position, where.durationSeconds > 0 ? where.durationSeconds : wanted[0]?.durationSeconds ?? 0)

    reportState(info.state === 'PLAYING', info.state === 'TRANSITIONING', wantsToPlay)

    if (info.state === 'PLAYING') {
      hasPlayed = true
    }

    if (info.status === 'ERROR_OCCURRED') {
      events?.onError(SPEAKER_ERROR)
    }

    // The last song in the speaker's queue finished
    if (info.state === 'STOPPED' && hasPlayed && wantsToPlay && !endReported && currentTrack === queued.length) {
      endReported = true
      events?.onEnded()
    }
  }

  const stopPolling = startPolling(poll, onLost)

  return {
    setEvents: (newEvents) => {
      events = newEvents
    },
    setTracks: (tracks, currentIndex) => {
      wanted = tracks.slice(Math.max(0, currentIndex))
      // The app chose this song, so it doesn't need reporting back
      reportedKey = wanted[0]?.key ?? null
      queue.run(sync)
    },
    setLoop: (newLoop) => {
      loop = newLoop
      queue.run(() => transport.call('SetPlayMode', { NewPlayMode: PLAY_MODES[newLoop] }).then(() => {}).catch(() => {}))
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
    // The group's own volume (the Sonos app, its buttons), not the app's volume for this device
    setVolume: () => {},
    setRate: () => {},
    stop: () => {
      wanted = []
      queued = []
      currentTrack = null
      reportedKey = null
      wantsToPlay = false
      queue.run(() => transport.pause().catch(() => {}))
    },
    dispose: () => {
      events = null
      stopPolling()
    },
  }
}
