import { apiBaseUrl } from '@/helpers/api'
import { authApiClient } from '@/helpers/api/apiClient'
import { deviceIdentity } from '@/helpers/remote'
import { stampDevices } from '@/helpers/ui/remoteHelper'
import { GetRemoteDevicesDto } from '@/interfaces/api/remote/GetRemoteDevicesDto'
import { RegisterDeviceRequest } from '@/interfaces/api/remote/RegisterDeviceRequest'
import { RemoteCommandDto } from '@/interfaces/api/remote/RemoteCommandDto'
import { UpdateDeviceStateRequest } from '@/interfaces/api/remote/UpdateDeviceStateRequest'
import { RemoteManager, RemoteState } from '@/interfaces/remote/RemoteManager'
import { loadDeviceId } from '@/remote/deviceId'
import { HttpTransportType, HubConnection, HubConnectionBuilder, HubConnectionState, LogLevel } from '@microsoft/signalr'

const HUB_PATH = '/hubs/remote'
const RECONNECT_DELAYS_MS = [0, 2000, 5000, 10000, 30000]
const MAX_RETRY_MS = 60000

const OFFLINE: RemoteState = { status: 'offline', thisDeviceId: null, devices: [], pickedDeviceId: null }

let state: RemoteState = OFFLINE
const stateListeners = new Set<() => void>()
const commandListeners = new Set<(_command: RemoteCommandDto) => void>()

let connection: HubConnection | null = null
let wanted = false
let retries = 0
let retryTimer: ReturnType<typeof setTimeout> | null = null
let lastState: UpdateDeviceStateRequest | null = null

const update = (changes: Partial<RemoteState>) => {
  state = { ...state, ...changes }
  stateListeners.forEach((listener) => listener())
}

const setDevices = (dto: GetRemoteDevicesDto) => {
  const others = dto.devices.filter((device) => device.deviceId !== state.thisDeviceId)
  update({ devices: stampDevices(others, state.devices, Date.now()) })
}

const register = async (hub: HubConnection) => {
  const request: RegisterDeviceRequest = { deviceId: state.thisDeviceId!, name: deviceIdentity.name, kind: deviceIdentity.kind }
  setDevices(await hub.invoke<GetRemoteDevicesDto>('RegisterDevice', request))
  update({ status: 'connected' })
  retries = 0

  if (lastState !== null) {
    await hub.invoke('UpdateDeviceState', lastState)
  }
}

const scheduleRetry = () => {
  if (!wanted || retryTimer !== null) {
    return
  }

  const delay = Math.min(MAX_RETRY_MS, 2000 * 2 ** retries)
  retries += 1
  retryTimer = setTimeout(() => {
    retryTimer = null
    connect()
  }, delay)
}

const connect = async () => {
  const hub = connection

  if (hub === null || hub.state !== HubConnectionState.Disconnected) {
    return
  }

  update({ status: 'connecting' })

  try {
    await hub.start()
    await register(hub)
  } catch {
    update({ status: 'offline', devices: [] })
    // Most often an expired access token: any API call refreshes it, ready for the next try
    await authApiClient.get('/api/Auth/GetCurrentUser').catch(() => {})
    await hub.stop().catch(() => {})
    scheduleRetry()
  }
}

const build = (): HubConnection => {
  const hub = new HubConnectionBuilder()
    .withUrl(`${apiBaseUrl}${HUB_PATH}`, {
      // Straight to a WebSocket: no negotiate request, so no CORS preflight, and the web's cookie goes with it
      transport: HttpTransportType.WebSockets,
      skipNegotiation: true,
      withCredentials: true,
      accessTokenFactory: async () => (await deviceIdentity.accessToken()) ?? '',
    })
    .withAutomaticReconnect(RECONNECT_DELAYS_MS)
    .configureLogging(LogLevel.None)
    .build()

  hub.on('DevicesChanged', setDevices)
  hub.on('Command', (command: RemoteCommandDto) => commandListeners.forEach((listener) => listener(command)))
  hub.onreconnecting(() => update({ status: 'connecting' }))
  hub.onreconnected(() => {
    register(hub).catch(() => hub.stop().catch(() => {}))
  })
  // Automatic reconnecting gave up (or the server closed it): keep trying, more slowly
  hub.onclose(() => {
    update({ status: 'offline', devices: [] })
    scheduleRetry()
  })

  return hub
}

/**
 * Remote control's connection to the API (SignalR). Registers this device, keeps the list of the user's other
 * devices, sends this device's playback when it changes and hands on commands from the others
 */
export const remoteManager: RemoteManager = {
  getState: () => state,
  subscribe: (listener) => {
    stateListeners.add(listener)
    return () => stateListeners.delete(listener)
  },
  start: () => {
    if (wanted) {
      return
    }

    wanted = true
    retries = 0
    loadDeviceId().then((thisDeviceId) => {
      if (!wanted) {
        return
      }

      update({ thisDeviceId })
      connection = build()
      connect()
    })
  },
  stop: () => {
    wanted = false
    lastState = null

    if (retryTimer !== null) {
      clearTimeout(retryTimer)
      retryTimer = null
    }

    const hub = connection
    connection = null
    hub?.stop().catch(() => {})
    update({ ...OFFLINE, thisDeviceId: state.thisDeviceId })
  },
  pick: (pickedDeviceId) => {
    if (state.pickedDeviceId !== pickedDeviceId) {
      update({ pickedDeviceId })
    }
  },
  updateState: (playback) => {
    lastState = playback

    if (connection?.state === HubConnectionState.Connected && state.status === 'connected') {
      connection.invoke('UpdateDeviceState', playback).catch(() => {})
    }
  },
  sendCommand: async (request) => {
    if (connection?.state !== HubConnectionState.Connected) {
      throw new Error("Can't reach your other devices right now")
    }

    try {
      await connection.invoke('SendCommand', request)
    } catch (error) {
      // A HubException's message is the server's own, user-safe error
      const message = error instanceof Error ? error.message.replace(/^.*HubException: /, '') : ''
      throw new Error(message.length > 0 ? message : "Couldn't reach that device")
    }
  },
  onCommand: (listener) => {
    commandListeners.add(listener)
    return () => commandListeners.delete(listener)
  },
}
