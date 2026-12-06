import { castContentType } from '@/cast/castContentType'
import { escapeXml } from '@/cast/upnp/xml'
import { toUpnpTime } from '@/cast/upnp/upnpTime'
import { AudioEngineTrack } from '@/interfaces/AudioEngine'
import { CastLinkItem } from '@/interfaces/api/player/GetCastLinksDto'

/** DIDL-Lite metadata for a song: what the speaker shows, and the stream's type so it knows how to play it */
export function didlFor(track: AudioEngineTrack, link: CastLinkItem): string {
  const cover = link.coverArtUrl !== null ? `<upnp:albumArtURI>${escapeXml(link.coverArtUrl)}</upnp:albumArtURI>` : ''

  return (
    '<DIDL-Lite xmlns="urn:schemas-upnp-org:metadata-1-0/DIDL-Lite/" xmlns:dc="http://purl.org/dc/elements/1.1/" ' +
    'xmlns:upnp="urn:schemas-upnp-org:metadata-1-0/upnp/">' +
    `<item id="${escapeXml(track.key)}" parentID="-1" restricted="1">` +
    `<dc:title>${escapeXml(track.title)}</dc:title>` +
    `<dc:creator>${escapeXml(track.artist)}</dc:creator>` +
    `<upnp:artist>${escapeXml(track.artist)}</upnp:artist>` +
    `<upnp:album>${escapeXml(track.album)}</upnp:album>` +
    cover +
    '<upnp:class>object.item.audioItem.musicTrack</upnp:class>' +
    `<res protocolInfo="http-get:*:${castContentType(track)}:*" duration="${toUpnpTime(track.durationSeconds)}.000">${escapeXml(link.streamUrl)}</res>` +
    '</item></DIDL-Lite>'
  )
}

/** The token a cast link carries, which identifies the song in what a speaker reports back (URLs can come back re-escaped) */
export const castTokenOf = (url: string): string => {
  const token = /[?&](?:amp;)?token=([^&]+)/.exec(url)?.[1]

  if (token === undefined) {
    return url
  }

  try {
    return decodeURIComponent(token)
  } catch {
    return token
  }
}
