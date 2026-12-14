import ModalSheet from '@/components/modals/ModalSheet'
import RemoteDeviceRow from '@/components/remote/RemoteDeviceRow'
import { remoteDeviceIcon, remoteDeviceSubtitle } from '@/helpers/ui/remoteHelper'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { SongItem } from '@/interfaces/api/shared/SongItem'
import { RemoteDevice } from '@/interfaces/remote/RemoteDevice'
import { makeCommonStyles } from '@/styles/commonStyles'
import { makeRemoteStyles } from '@/styles/remoteStyles'
import { Text, View } from 'react-native'

interface RemoteDevicePickerProps {
  visible: boolean
  devices: RemoteDevice[]
  /** The other device being controlled, if any */
  controlledId: string | null
  /** What this device has loaded */
  thisSong: SongItem | null
  thisIsPlaying: boolean
  onSelectDevice: (_deviceId: string) => void
  onSelectThisDevice: () => void
  onClose: () => void
}

/** "Your devices": this one and the user's other signed-in devices, each with what it's playing */
export default function RemoteDevicePicker(props: RemoteDevicePickerProps) {
  const { visible, devices, controlledId, thisSong, thisIsPlaying, onSelectDevice, onSelectThisDevice, onClose } = props
  const common = useThemedStyles(makeCommonStyles)
  const styles = useThemedStyles(makeRemoteStyles)
  const thisSubtitle = thisSong === null
    ? 'Not playing'
    : `${thisIsPlaying ? '' : 'Paused · '}${thisSong.title} · ${thisSong.artistName}`

  return (
    <ModalSheet visible={visible} label="Your devices" onClose={onClose}>
      <Text style={common.modalTitle}>Your devices</Text>
      <View style={styles.pickerList}>
        <View style={styles.pickerList} accessibilityRole="radiogroup" accessibilityLabel="Your devices">
          <RemoteDeviceRow icon="devices" name="This device" subtitle={thisSubtitle} selected={controlledId === null} onPress={onSelectThisDevice} />
          {devices.map((device) => (
            <RemoteDeviceRow
              key={device.deviceId}
              icon={remoteDeviceIcon(device.kind)}
              name={device.name}
              subtitle={remoteDeviceSubtitle(device)}
              selected={device.deviceId === controlledId}
              onPress={() => onSelectDevice(device.deviceId)}
            />
          ))}
        </View>
        <Text style={styles.pickerHint}>PICK A DEVICE TO PLAY ON IT OR CONTROL IT FROM HERE</Text>
      </View>
    </ModalSheet>
  )
}
