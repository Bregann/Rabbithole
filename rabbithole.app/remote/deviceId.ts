import { preferenceStorage } from '@/helpers/storage'

const DEVICE_ID_KEY = 'rabbithole_remote_device_id'
const ID_ALPHABET = 'abcdefghijklmnopqrstuvwxyz0123456789'

/** Only has to tell this user's own devices apart, so Math.random is plenty */
const newDeviceId = (): string =>
  Array.from({ length: 24 }, () => ID_ALPHABET[Math.floor(Math.random() * ID_ALPHABET.length)]).join('')

/** This install's id for remote control, made once and kept */
export const loadDeviceId = async (): Promise<string> => {
  const saved = await preferenceStorage.getItem(DEVICE_ID_KEY)

  if (saved !== null && /^[a-z0-9]{24}$/.test(saved)) {
    return saved
  }

  const created = newDeviceId()
  await preferenceStorage.setItem(DEVICE_ID_KEY, created)
  return created
}
