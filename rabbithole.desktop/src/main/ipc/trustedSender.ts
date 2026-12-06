import { IpcMainInvokeEvent } from 'electron'

let trustedOrigin: string | null = null

/** The server the window shows: only its pages may use the network bridge */
export function setTrustedOrigin(origin: string | null) {
  trustedOrigin = origin
}

export function isTrustedSender(event: IpcMainInvokeEvent): boolean {
  const url = event.senderFrame?.url

  if (url === undefined || trustedOrigin === null) {
    return false
  }

  try {
    return new URL(url).origin === trustedOrigin && event.senderFrame === event.sender.mainFrame
  } catch {
    return false
  }
}

export function assertTrustedSender(event: IpcMainInvokeEvent) {
  if (!isTrustedSender(event)) {
    throw new Error('Not allowed')
  }
}
