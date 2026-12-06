import { replyLocation } from '@/cast/network/replyLocation'
import { LocalNetwork } from '@/interfaces/cast/LocalNetwork'
import { ssdp } from '@/modules/ssdp'

const REQUEST_TIMEOUT_MS = 5000

const createLocalNetwork = (module: NonNullable<typeof ssdp>): LocalNetwork => ({
  search: async (searchTargets, timeoutMs) => {
    const replies = await module.search(searchTargets, timeoutMs)
    return replies.map((reply) => ({ ...reply, location: replyLocation(reply.location, reply.address) }))
  },
  request: async (url, request) => {
    const controller = new AbortController()
    const timer = setTimeout(() => controller.abort(), REQUEST_TIMEOUT_MS)

    try {
      const response = await fetch(url, { method: request.method, headers: request.headers, body: request.body, signal: controller.signal })
      return { status: response.status, body: await response.text() }
    } finally {
      clearTimeout(timer)
    }
  },
})

/** Android: SSDP through the native module, HTTP through fetch (no CORS in a native app) */
export const localNetwork: LocalNetwork | null = ssdp === null ? null : createLocalNetwork(ssdp)
