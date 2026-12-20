import { castContentType } from '@/cast/castContentType'
import { createStateReporter, itemIdOf, SPEAKER_ERROR } from '@/cast/engineState'
import { fetchCastLinks } from '@/helpers/api/castLinks'
import { AudioEngineEvents, AudioEngineLoop, AudioEngineTrack } from '@/interfaces/AudioEngine'
import { CastLinkItem } from '@/interfaces/api/player/GetCastLinksDto'
import { CastMediaClient, CastMediaStatus, CastQueueItem, CastQueueItemStatus, CastRepeatMode } from '@/interfaces/cast/CastMediaClient'
import { CastSessionEngine } from '@/interfaces/cast/CastProvider'

const REPEAT_MODES: Record<AudioEngineLoop, CastRepeatMode> = {
  none: 'REPEAT_OFF',
  one: 'REPEAT_SINGLE',
  all: 'REPEAT_ALL',
}

/**
 * Songs after the current one the speaker is given. It plays through them by itself, so the music keeps going while
 * the app is asleep in the background and can't add more. Each song is about 1.5 KB of the 64 KB a Cast message can
 * hold, and the whole list is sent on every load
 */
export const SPEAKER_LOOK_AHEAD = 20

const dataOf = (item: CastQueueItemStatus) => item.customData as { key?: string, quality?: string } | null

const itemIdOfQueueItem = (item: CastQueueItemStatus): string | null => {
  const data = dataOf(item)
  return data?.key !== undefined ? `${data.key}|${data.quality}` : null
}

const toQueueItem = (track: AudioEngineTrack, link: CastLinkItem): CastQueueItem => ({
  contentUrl: link.streamUrl,
  contentType: castContentType(track),
  durationSeconds: track.durationSeconds,
  title: track.title,
  artist: track.artist,
  album: track.album,
  imageUrl: link.coverArtUrl,
  customData: { key: track.key, quality: track.quality },
})

/**
 * Plays through a Chromecast. The speaker holds the current song and the next SPEAKER_LOOK_AHEAD in its own queue,
 * so it carries on to the next song by itself (even with the phone asleep) and reports the change back. A song it
 * can't play is reported once (onTrackError), and the player moves on to the next.
 *
 * The Cast senders can append to the speaker's queue but this doesn't remove, reorder or jump within it. So when
 * only songs were added at the end they're appended without interrupting; any other change to what's coming up
 * loads the queue again at the current position (a short re-buffer). Previous goes through the app, which loads it.
 *
 * Volume stays the speaker's own (its buttons, or the phone's volume keys), rather than following the app's
 * volume for this device.
 */
export function createChromecastEngine(client: CastMediaClient): CastSessionEngine {
  let events: AudioEngineEvents | null = null
  let loop: AudioEngineLoop = 'none'
  /** What the app last asked for: the current song first, then the ones after it */
  let wanted: AudioEngineTrack[] = []
  /** The speaker's queue as of its last status (or what was just sent), as item ids */
  let speakerItems: string[] = []
  let speakerCurrent: string | null = null
  /** The entry last reported through onTrackChange (or chosen by the app), so each change is reported once */
  let reportedKey: string | null = null
  let position = 0
  let wantsToPlay = false
  let endReported = false
  /** The speaker's item last reported as failed, so a failure seen in several statuses is reported once */
  let failedItemId: number | null | undefined

  const reportState = createStateReporter(() => events)

  // Commands reach the speaker one at a time, in order: a seek has to arrive after the load it belongs to.
  // The first waits for the speaker's status, so a session picked up after a restart isn't reloaded needlessly
  let chain: Promise<void> = client.getStatus().then((status) => {
    // A song that failed before this session was picked up isn't this queue's to skip
    if (status?.playerState === 'IDLE' && status.idleReason === 'ERROR') {
      failedItemId = status.currentItemId
    }

    onStatus(status)
  }).catch(() => {})
  const run = (command: () => Promise<void>) => {
    chain = chain.then(command).catch(() => events?.onError(SPEAKER_ERROR))
  }

  const linksFor = (tracks: AudioEngineTrack[]) =>
    fetchCastLinks(tracks.map((track) => ({ songId: track.songId, coverArtId: track.coverArtId })), tracks[0].quality)

  const load = async (startSeconds: number) => {
    const links = await linksFor(wanted)
    speakerItems = wanted.map(itemIdOf)
    speakerCurrent = speakerItems[0]
    endReported = false
    failedItemId = undefined

    await client.load(wanted.map((track, i) => toQueueItem(track, links[i])), startSeconds, wantsToPlay, REPEAT_MODES[loop])
  }

  const append = async (tracks: AudioEngineTrack[]) => {
    const links = await linksFor(tracks)
    speakerItems = [...speakerItems, ...tracks.map(itemIdOf)]
    await client.append(tracks.map((track, i) => toQueueItem(track, links[i])))
  }

  /** Brings the speaker's queue in line with `wanted`, interrupting the current song only when it has to */
  const syncQueue = async () => {
    if (wanted.length === 0) {
      return
    }

    const wantedItems = wanted.map(itemIdOf)
    const currentAt = speakerCurrent === null ? -1 : speakerItems.indexOf(speakerCurrent)
    const ahead = currentAt < 0 ? [] : speakerItems.slice(currentAt)
    const sameSong = ahead[0] === wantedItems[0]
    const onlyAppended = sameSong && ahead.length <= wantedItems.length && ahead.every((item, i) => item === wantedItems[i])

    if (onlyAppended) {
      if (ahead.length < wantedItems.length) {
        await append(wanted.slice(ahead.length))
      }

      return
    }

    // The same song carries on where it was; a different one starts from the top (the app seeks if it wants)
    await load(sameSong ? position : 0)
  }

  const onStatus = (status: CastMediaStatus | null) => {
    if (status === null) {
      return
    }

    speakerItems = status.items.map(itemIdOfQueueItem).filter((item): item is string => item !== null)
    const current = status.items.find((item) => item.itemId === status.currentItemId)
    speakerCurrent = current !== undefined ? itemIdOfQueueItem(current) : null

    const key = current !== undefined ? dataOf(current)?.key ?? null : null

    if (key !== null && key !== reportedKey) {
      reportedKey = key
      events?.onTrackChange(key)
    }

    const loading = status.playerState === 'BUFFERING' || status.playerState === 'LOADING'
    reportState(status.playerState === 'PLAYING', loading, wantsToPlay)

    if (status.playerState === 'IDLE') {
      if (status.idleReason === 'ERROR') {
        if (status.currentItemId !== failedItemId) {
          failedItemId = status.currentItemId
          events?.onTrackError(SPEAKER_ERROR)
        }
      } else if (status.idleReason === 'FINISHED' && current === undefined && !endReported) {
        // The last song in the speaker's queue finished
        endReported = true
        events?.onEnded()
      }
    }
  }

  const stopStatus = client.onStatus(onStatus)
  const stopProgress = client.onProgress((progress, duration) => {
    position = progress
    events?.onProgress(progress, duration > 0 ? duration : wanted[0]?.durationSeconds ?? 0)
  })

  return {
    lookAhead: SPEAKER_LOOK_AHEAD,
    setEvents: (newEvents) => {
      events = newEvents
    },
    setTracks: (tracks, currentIndex) => {
      wanted = tracks.slice(Math.max(0, currentIndex))
      // The app chose this song, so it doesn't need reporting back
      reportedKey = wanted[0]?.key ?? null
      run(syncQueue)
    },
    setLoop: (newLoop) => {
      if (newLoop === loop) {
        return
      }

      loop = newLoop

      // The repeat mode is set with a load, so load again where we are
      if (speakerCurrent !== null) {
        run(() => load(position))
      }
    },
    play: () => {
      wantsToPlay = true
      run(() => client.play())
    },
    pause: () => {
      wantsToPlay = false
      run(() => client.pause())
    },
    seek: (seconds) => {
      position = seconds
      run(() => client.seek(seconds))
    },
    setVolume: () => {},
    setRate: () => {},
    stop: () => {
      wanted = []
      speakerItems = []
      speakerCurrent = null
      reportedKey = null
      wantsToPlay = false
      run(() => client.stop())
    },
    dispose: () => {
      events = null
      stopStatus()
      stopProgress()
    },
  }
}
