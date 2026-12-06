import { IconName } from '@/components/common/Icon'
import { CastDevice } from '@/interfaces/cast/CastDevice'

export const castDeviceIcon = (device: CastDevice): IconName => (device.hasScreen ? 'tv' : 'speaker')

export const castDeviceLabel = (device: CastDevice, connecting: boolean): string =>
  connecting ? `${device.name} · connecting…` : device.name
