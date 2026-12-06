import { AV_TRANSPORT, soapAction } from '@/cast/upnp/upnpSoap'
import { fromUpnpTime, toUpnpTime } from '@/cast/upnp/upnpTime'
import { LocalNetwork } from '@/interfaces/cast/LocalNetwork'

/** PLAYING, PAUSED_PLAYBACK, STOPPED, TRANSITIONING or NO_MEDIA_PRESENT */
export type TransportState = string

export interface TransportInfo {
  state: TransportState
  /** OK, or ERROR_OCCURRED when the renderer couldn't play the song */
  status: string
}

export interface PositionInfo {
  /** 1-based number of the track in the renderer's queue (Sonos) or 1 */
  track: number
  trackUri: string
  positionSeconds: number
  durationSeconds: number
}

/** The AVTransport actions every renderer has, bound to one renderer's control URL */
export function avTransport(network: LocalNetwork, controlUrl: string) {
  const call = (action: string, args: Record<string, string | number> = {}) =>
    soapAction(network, controlUrl, AV_TRANSPORT, action, { InstanceID: 0, ...args })

  return {
    call,
    setUri: (uri: string, metadata: string) => call('SetAVTransportURI', { CurrentURI: uri, CurrentURIMetaData: metadata }).then(() => {}),
    setNextUri: (uri: string, metadata: string) => call('SetNextAVTransportURI', { NextURI: uri, NextURIMetaData: metadata }).then(() => {}),
    play: () => call('Play', { Speed: 1 }).then(() => {}),
    pause: () => call('Pause').then(() => {}),
    stop: () => call('Stop').then(() => {}),
    seek: (seconds: number) => call('Seek', { Unit: 'REL_TIME', Target: toUpnpTime(seconds) }).then(() => {}),
    seekToTrack: (trackNumber: number) => call('Seek', { Unit: 'TRACK_NR', Target: trackNumber }).then(() => {}),
    getTransportInfo: async (): Promise<TransportInfo> => {
      const reply = await call('GetTransportInfo')
      return { state: reply.CurrentTransportState ?? '', status: reply.CurrentTransportStatus ?? 'OK' }
    },
    getPositionInfo: async (): Promise<PositionInfo> => {
      const reply = await call('GetPositionInfo')
      return {
        track: Number(reply.Track) || 1,
        trackUri: reply.TrackURI ?? '',
        positionSeconds: fromUpnpTime(reply.RelTime ?? ''),
        durationSeconds: fromUpnpTime(reply.TrackDuration ?? ''),
      }
    },
  }
}

export type AvTransport = ReturnType<typeof avTransport>
