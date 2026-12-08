import { keychainHelper } from '@/helpers/auth/native/keychainHelper'
import { RemoteDeviceIdentity } from '@/interfaces/RemoteDeviceIdentity'
import { Platform } from 'react-native'

const constants = Platform.constants as { Model?: string, Brand?: string }

/** The phone's model, e.g. "Pixel 8" */
const modelName = (): string => {
  const model = constants.Model?.trim() ?? ''
  return model.length > 0 ? model : 'Android phone'
}

export const deviceIdentity: RemoteDeviceIdentity = {
  kind: 'Android',
  name: modelName(),
  accessToken: () => keychainHelper.getAccessToken(),
}
