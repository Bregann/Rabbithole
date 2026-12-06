/** A device's reply to an SSDP search */
export interface SsdpResponse {
  /** The device description's URL */
  location: string
  /** The search target it answered */
  st: string
  usn: string
  server: string
}

export interface LocalNetworkRequest {
  method: 'GET' | 'POST'
  headers?: Record<string, string>
  body?: string
}

export interface LocalNetworkResponse {
  status: number
  body: string
}

/**
 * What UPnP casting (DLNA, Sonos) needs from the platform: an SSDP search and plain HTTP to devices on the home
 * network. Android does both itself (a native module for the UDP); the desktop app does them in Electron's main
 * process, because a web page can't send UDP and the devices don't allow cross-origin requests.
 */
export interface LocalNetwork {
  search: (_searchTargets: string[], _timeoutMs: number) => Promise<SsdpResponse[]>
  /** Resolves with any HTTP status (UPnP reports errors as 500 with a body); rejects only when the device can't be reached */
  request: (_url: string, _request: LocalNetworkRequest) => Promise<LocalNetworkResponse>
}
