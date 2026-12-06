import { LocalNetworkRequest, LocalNetworkResponse } from '../../shared/bridgeTypes'
import { isLocalDeviceUrl } from './privateAddress'

const REQUEST_TIMEOUT_MS = 5000

/** Plain HTTP to a speaker for the page, which can't make it itself (speakers don't allow cross-origin requests) */
export async function deviceRequest(url: string, request: LocalNetworkRequest): Promise<LocalNetworkResponse> {
  if (!isLocalDeviceUrl(url)) {
    throw new Error('Only devices on the home network can be reached')
  }

  const response = await fetch(url, {
    method: request.method === 'POST' ? 'POST' : 'GET',
    headers: request.headers,
    body: request.body,
    signal: AbortSignal.timeout(REQUEST_TIMEOUT_MS),
  })

  return { status: response.status, body: await response.text() }
}
