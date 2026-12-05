// A tiny toast bus: mutations and the API client post messages, ToastHost shows them
export type NotificationKind = 'success' | 'error'

export interface AppNotification {
  id: number
  kind: NotificationKind
  message: string
}

type Listener = (_notification: AppNotification) => void

const listeners = new Set<Listener>()
let nextId = 1

const notify = (kind: NotificationKind, message: string) => {
  const notification = { id: nextId++, kind, message }
  listeners.forEach((listener) => listener(notification))
}

export const notificationHelper = {
  success: (message: string) => notify('success', message),
  error: (message: string) => notify('error', message),
  subscribe: (listener: Listener) => {
    listeners.add(listener)
    return () => {
      listeners.delete(listener)
    }
  },
}
