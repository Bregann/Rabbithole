import { RemoteCommandDto } from '@/interfaces/api/remote/RemoteCommandDto'
import { SendRemoteCommandRequest } from '@/interfaces/api/remote/SendRemoteCommandRequest'
import { UpdateDeviceStateRequest } from '@/interfaces/api/remote/UpdateDeviceStateRequest'
import { RemoteDevice } from '@/interfaces/remote/RemoteDevice'

export type RemoteConnectionStatus = 'offline' | 'connecting' | 'connected'

export interface RemoteState {
  status: RemoteConnectionStatus
  /** This install's id, once loaded */
  thisDeviceId: string | null
  /** The user's other connected devices */
  devices: RemoteDevice[]
  /** The device picked in the device list to control, if any */
  pickedDeviceId: string | null
}

/** The live connection to the user's other devices (remote/remoteManager.ts) */
export interface RemoteManager {
  getState: () => RemoteState
  subscribe: (_listener: () => void) => () => void
  /** Connects, and keeps reconnecting until stop */
  start: () => void
  stop: () => void
  /** Picks another device to show and control in the player, or null for none */
  pick: (_deviceId: string | null) => void
  /** Tells the other devices what this one is playing; sent again after a reconnect */
  updateState: (_state: UpdateDeviceStateRequest) => void
  /** Rejects with a message to show when the command can't be delivered */
  sendCommand: (_request: SendRemoteCommandRequest) => Promise<void>
  /** Calls back with each command another device sends this one; returns the unsubscribe */
  onCommand: (_listener: (_command: RemoteCommandDto) => void) => () => void
}
