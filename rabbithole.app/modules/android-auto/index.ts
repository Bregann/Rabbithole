import { NativeModule, requireOptionalNativeModule } from 'expo'

import { SongItem } from '@/interfaces/api/shared/SongItem'

type AndroidAutoEvents = {
  /** Android Auto (or a car running Android) connected to the car service */
  onCarConnected: () => void
}

declare class AndroidAutoModule extends NativeModule<AndroidAutoEvents> {
  /** Whether the car service has its own sign-in */
  isLinked(): Promise<boolean>
  /** Gives the car service a sign-in of its own (from Auth/CreateCarSession) */
  link(_apiUrl: string, _accessToken: string, _refreshToken: string, _quality: string): Promise<void>
  setQuality(_quality: string): Promise<void>
  /** The loudness (LUFS) songs are evened out to in the car. Null when levelling is off */
  setTargetLoudness(_target: number | null): Promise<void>
  /** Revokes and forgets the car's sign-in and stops anything it's playing */
  unlink(): Promise<void>
  /** Carries on the app's queue in the car. False when no car is connected */
  handOff(_songs: SongItem[], _index: number, _positionMs: number, _play: boolean): Promise<boolean>
  /** True when the car played since the app last had the queue, so the app should load the saved queue */
  takeBack(): Promise<boolean>
}

/** Null in a build made before this module was added (or on the web) */
export const androidAuto = requireOptionalNativeModule<AndroidAutoModule>('AndroidAuto')
