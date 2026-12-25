import { QueueStorage } from '@/interfaces/player/QueueStorage'

const keyFor = (name: string) => `rabbithole-queue-${name}`

export const queueStorage: QueueStorage = {
  read: async (name) => {
    try {
      return window.localStorage.getItem(keyFor(name))
    } catch {
      return null
    }
  },
  write: async (name, json) => {
    window.localStorage.setItem(keyFor(name), json)
  },
  remove: async (name) => {
    window.localStorage.removeItem(keyFor(name))
  },
}
