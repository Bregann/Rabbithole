import CastDeviceOption from '@/components/cast/CastDeviceOption'
import ModalSheet from '@/components/modals/ModalSheet'
import { castDeviceDetail, castDeviceIcon, castSearchingLabel } from '@/helpers/ui/castHelper'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { CastDevice } from '@/interfaces/cast/CastDevice'
import { CastConnectionStatus } from '@/interfaces/cast/CastState'
import { makeCastStyles } from '@/styles/castStyles'
import { makeCommonStyles } from '@/styles/commonStyles'
import { Text, View } from 'react-native'

interface CastDevicePickerProps {
  visible: boolean
  devices: CastDevice[]
  status: CastConnectionStatus
  /** The device being connected to or played on */
  current: CastDevice | null
  onSelectDevice: (_device: CastDevice) => void
  onSelectThisDevice: () => void
  onClose: () => void
}

/** "Play on": this device, then the speakers and TVs found on the network, by name, each with what it is */
export default function CastDevicePicker({ visible, devices, status, current, onSelectDevice, onSelectThisDevice, onClose }: CastDevicePickerProps) {
  const common = useThemedStyles(makeCommonStyles)
  const styles = useThemedStyles(makeCastStyles)
  // The device in use stays listed even if discovery hasn't found it (again) yet
  const listed = current !== null && !devices.some((device) => device.id === current.id) ? [current, ...devices] : devices

  return (
    <ModalSheet visible={visible} label="Play on" onClose={onClose}>
      <Text style={common.modalTitle}>Play on</Text>
      <View style={styles.pickerList}>
        <View style={styles.pickerList} accessibilityRole="radiogroup" accessibilityLabel="Play on">
          <CastDeviceOption icon="phone" name="This device" detail="Its own speakers" selected={status === 'idle'} onPress={onSelectThisDevice} />
          {listed.map((device) => (
            <CastDeviceOption
              key={device.id}
              icon={castDeviceIcon(device)}
              name={device.name}
              detail={castDeviceDetail(device, status === 'connecting' && current?.id === device.id)}
              selected={status !== 'idle' && current?.id === device.id}
              onPress={() => onSelectDevice(device)}
            />
          ))}
        </View>
        <Text style={styles.pickerSearching} accessibilityLiveRegion="polite">{castSearchingLabel(devices.length)}</Text>
      </View>
    </ModalSheet>
  )
}
