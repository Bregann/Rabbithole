import type { GetCurrentUserDto } from '@/interfaces/api/auth/GetCurrentUserDto'
import type { SongItem } from '@/interfaces/api/shared/SongItem'
import type { StreamQuality } from '@/interfaces/api/enums/StreamQuality'
import type { CastState } from '@/interfaces/cast/CastState'
import type { CollectionDownloadStatus } from '@/interfaces/downloads/CollectionDownloadStatus'
import type { CacheStatus } from '@/interfaces/player/CacheStatus'
import type { PlaySource } from '@/interfaces/player/PlaySource'
import type { RepeatMode } from '@/interfaces/player/RepeatMode'
import type { VolumeMode } from '@/interfaces/player/VolumeMode'
import type { RemoteConnectionStatus } from '@/interfaces/remote/RemoteManager'
import type { RemoteDevice } from '@/interfaces/remote/RemoteDevice'
import { createContext, useContext } from 'react'
import { fn } from 'storybook/test'

/**
 * Everything outside a component that Storybook stands in for: the player, the signed-in user, other devices, casting,
 * this device's settings and the current route. The app's contexts and hooks are swapped for the modules in
 * .storybook/mocks (see main.ts), which read this. A story changes it with `parameters: { world: { ... } }`.
 */
export interface StoryWorld {
  player: {
    queue: SongItem[]
    index: number
    source: PlaySource | null
    shuffle: boolean
    repeat: RepeatMode
    isPlaying: boolean
    isBuffering: boolean
  }
  progress: { position: number, duration: number }
  user: GetCurrentUserDto | null
  remote: { status: RemoteConnectionStatus, devices: RemoteDevice[], controlled: RemoteDevice | null }
  cast: CastState
  settings: { quality: StreamQuality, preloadCount: number, volume: number, volumeMode: VolumeMode, discordPresence: boolean, spokenSpeed: number }
  /** A song's cache state, by id; songs not listed are 'stream' */
  cache: Record<string, CacheStatus>
  download: CollectionDownloadStatus
  route: { pathname: string, params: Record<string, string> }
}

export type StoryWorldOverrides = { [K in keyof StoryWorld]?: Partial<StoryWorld[K]> }

export const defaultWorld: StoryWorld = {
  player: { queue: [], index: -1, source: null, shuffle: false, repeat: 'off', isPlaying: false, isBuffering: false },
  progress: { position: 0, duration: 0 },
  user: { username: 'ben', isAdmin: true },
  remote: { status: 'connected', devices: [], controlled: null },
  cast: { available: true, devices: [], status: 'idle', device: null },
  settings: { quality: 'High', preloadCount: 3, volume: 0.8, volumeMode: 'Normal', discordPresence: false, spokenSpeed: 1 },
  cache: {},
  download: { state: 'none', downloadedSongs: 0, totalSongs: 0, bytes: 0 },
  route: { pathname: '/', params: {} },
}

export const mergeWorld = (overrides: StoryWorldOverrides | undefined): StoryWorld => {
  const world = { ...defaultWorld } as Record<string, unknown>

  for (const [key, value] of Object.entries(overrides ?? {})) {
    const base = defaultWorld[key as keyof StoryWorld]
    world[key] = value !== null && typeof value === 'object' && !Array.isArray(value) && base !== null && typeof base === 'object'
      ? { ...base, ...value }
      : value
  }

  return world as unknown as StoryWorld
}

/**
 * The actions the mocks hand out, as spies, so a story's play steps can check what a press did
 * (e.g. `expect(worldActions.player.next).toHaveBeenCalled()`). Cleared before every story
 */
export const worldActions = {
  player: {
    play: fn().mockName('player.play'),
    togglePlay: fn().mockName('player.togglePlay'),
    seek: fn().mockName('player.seek'),
    skipBy: fn().mockName('player.skipBy'),
    next: fn().mockName('player.next'),
    previous: fn().mockName('player.previous'),
    playAt: fn().mockName('player.playAt'),
    toggleShuffle: fn().mockName('player.toggleShuffle'),
    cycleRepeat: fn().mockName('player.cycleRepeat'),
    addNext: fn().mockName('player.addNext'),
    addToEnd: fn().mockName('player.addToEnd'),
    removeAt: fn().mockName('player.removeAt'),
    move: fn().mockName('player.move'),
    clearUpcoming: fn().mockName('player.clearUpcoming'),
    stop: fn().mockName('player.stop'),
    setSongFavourite: fn().mockName('player.setSongFavourite'),
    saveQueueNow: fn(async () => {}).mockName('player.saveQueueNow'),
    resumeSavedQueue: fn(async () => true).mockName('player.resumeSavedQueue'),
  },
  songActions: {
    openSongActions: fn().mockName('songActions.openSongActions'),
    openAddToPlaylist: fn().mockName('songActions.openAddToPlaylist'),
  },
  remote: {
    chooseDevice: fn().mockName('remote.chooseDevice'),
    chooseThisDevice: fn().mockName('remote.chooseThisDevice'),
    command: fn().mockName('remote.command'),
  },
  cast: {
    connect: fn().mockName('cast.connect'),
    disconnect: fn().mockName('cast.disconnect'),
  },
  settings: {
    setQuality: fn().mockName('settings.setQuality'),
    setPreloadCount: fn().mockName('settings.setPreloadCount'),
    setVolume: fn().mockName('settings.setVolume'),
    setVolumeMode: fn().mockName('settings.setVolumeMode'),
    setDiscordPresence: fn().mockName('settings.setDiscordPresence'),
    setSpokenSpeed: fn().mockName('settings.setSpokenSpeed'),
  },
  auth: {
    login: fn(async () => null).mockName('auth.login'),
    logout: fn(async () => {}).mockName('auth.logout'),
  },
  router: {
    push: fn().mockName('router.push'),
    replace: fn().mockName('router.replace'),
    navigate: fn().mockName('router.navigate'),
    back: fn().mockName('router.back'),
    dismiss: fn().mockName('router.dismiss'),
    canGoBack: fn(() => true).mockName('router.canGoBack'),
    setParams: fn().mockName('router.setParams'),
  },
  toggleFavourite: fn().mockName('toggleFavourite'),
}

export const clearWorldActions = () => {
  for (const group of Object.values(worldActions)) {
    const spies = typeof group === 'function' ? [group] : Object.values(group)
    spies.forEach((spy) => spy.mockClear())
  }
}

const WorldContext = createContext<StoryWorld>(defaultWorld)

interface WorldProviderProps {
  world: StoryWorld
  children: React.ReactNode
}

export function WorldProvider({ world, children }: WorldProviderProps) {
  return <WorldContext.Provider value={world}>{children}</WorldContext.Provider>
}

export const useWorld = () => useContext(WorldContext)
