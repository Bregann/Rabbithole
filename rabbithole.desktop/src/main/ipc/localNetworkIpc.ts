import { ipcMain } from 'electron'
import { IpcChannels, LocalNetworkRequest } from '../../shared/bridgeTypes'
import { deviceRequest } from '../network/deviceRequest'
import { ssdpSearch } from '../network/ssdpSearch'
import { assertTrustedSender } from './trustedSender'

/** SSDP and HTTP to speakers, for Sonos and DLNA */
export function registerLocalNetworkIpc() {
  ipcMain.handle(IpcChannels.NetworkSearch, (event, targets: unknown, timeoutMs: unknown) => {
    assertTrustedSender(event)
    const searchTargets = Array.isArray(targets) ? targets.filter((target): target is string => typeof target === 'string') : []
    return ssdpSearch(searchTargets, Number(timeoutMs) || 2500)
  })

  ipcMain.handle(IpcChannels.NetworkRequest, (event, url: unknown, request: unknown) => {
    assertTrustedSender(event)
    return deviceRequest(String(url), (request ?? { method: 'GET' }) as LocalNetworkRequest)
  })
}
