import { IconName } from '@/components/common/Icon'
import { RemoteDeviceKind } from '@/interfaces/api/enums/RemoteDeviceKind'
import { RemoteDeviceItem } from '@/interfaces/api/remote/GetRemoteDevicesDto'
import { RemoteDevice } from '@/interfaces/remote/RemoteDevice'

const BROWSERS: [RegExp, string][] = [[/Edg\//, 'Edge'], [/OPR\//, 'Opera'], [/Firefox\//, 'Firefox'], [/Chrome\//, 'Chrome'], [/Safari\//, 'Safari']]
const SYSTEMS: [RegExp, string][] = [[/Windows/, 'Windows'], [/Android/, 'Android'], [/iPhone|iPad/, 'iOS'], [/Mac OS X/, 'macOS'], [/CrOS/, 'ChromeOS'], [/Linux/, 'Linux']]

const firstMatch = (text: string, patterns: [RegExp, string][]): string | null =>
  patterns.find(([pattern]) => pattern.test(text))?.[1] ?? null

/** "Chrome on Windows", from the browser's user agent */
export const browserDeviceName = (userAgent: string): string => {
  const browser = firstMatch(userAgent, BROWSERS) ?? 'Browser'
  const system = firstMatch(userAgent, SYSTEMS)
  return system === null ? browser : `${browser} on ${system}`
}

export const remoteDeviceIcon = (kind: RemoteDeviceKind): IconName => {
  switch (kind) {
    case 'Android':
      return 'phone'
    case 'Desktop':
      return 'laptop'
    case 'Web':
      return 'browser'
  }
}

/** "Harbour Lights · The Lowlands", "Paused · Harbour Lights" or "Not playing" */
export const remoteDeviceSubtitle = (device: RemoteDeviceItem): string => {
  if (device.currentSong === null) {
    return 'Not playing'
  }

  const song = `${device.currentSong.title} · ${device.currentSong.artistName}`
  return device.isPlaying ? song : `Paused · ${song}`
}

/**
 * Where a remote device's song has got to now. Devices only report changes, so while it plays the position counts
 * on from the last report (timed on this device's clock, so the two clocks never need to agree)
 */
export const remotePosition = (device: RemoteDevice, now: number): number => {
  const duration = device.currentSong?.durationSeconds ?? 0
  const position = device.isPlaying ? device.positionSeconds + Math.max(0, now - device.receivedAt) / 1000 : device.positionSeconds
  return duration > 0 ? Math.min(position, duration) : position
}

/**
 * Which other device the player should show and control: the one picked (or last given a command) while it's
 * still connected, otherwise one that's playing, otherwise, when this device has nothing loaded, one with a song
 * paused. Null while this device is playing: it's then the one in charge
 */
export const deviceToControl = (devices: RemoteDevice[], pickedDeviceId: string | null, playingHere: boolean, songHere: boolean): RemoteDevice | null => {
  if (playingHere) {
    return null
  }

  return devices.find((device) => device.deviceId === pickedDeviceId)
    ?? devices.find((device) => device.isPlaying)
    ?? (songHere ? undefined : devices.find((device) => device.currentSong !== null))
    ?? null
}

/**
 * Stamps each device with when its playback was reported. A device whose playback hasn't changed keeps its old
 * time: the list arrives whole whenever any one device changes, and its position is as old as its own last report
 */
export const stampDevices = (devices: RemoteDeviceItem[], previous: RemoteDevice[], now: number): RemoteDevice[] =>
  devices.map((device) => {
    const before = previous.find((candidate) => candidate.deviceId === device.deviceId)
    const unchanged = before !== undefined
      && before.positionSeconds === device.positionSeconds
      && before.isPlaying === device.isPlaying
      && before.currentSong?.id === device.currentSong?.id

    return { ...device, receivedAt: unchanged ? before.receivedAt : now }
  })
