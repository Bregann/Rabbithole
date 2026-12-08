import Cover from '@/components/common/Cover'
import IconButton from '@/components/common/IconButton'
import RemoteControl from '@/components/remote/RemoteControl'
import RemotePlayingOnLabel from '@/components/remote/RemotePlayingOnLabel'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { RemoteDevice } from '@/interfaces/remote/RemoteDevice'
import { makePlayerStyles } from '@/styles/playerStyles'
import { Text, View } from 'react-native'

interface RemoteMiniPlayerProps {
  device: RemoteDevice
  bottom: number
  onTogglePlay: () => void
}

/** The phone's mini player while controlling another device */
export default function RemoteMiniPlayer({ device, bottom, onTogglePlay }: RemoteMiniPlayerProps) {
  const styles = useThemedStyles(makePlayerStyles)
  const song = device.currentSong

  return (
    <View style={[styles.mini, { bottom }]}>
      <View style={styles.miniInfo}>
        <Cover coverArtId={song?.coverArtId ?? null} size={42} radius={3} />
        <View style={styles.songText}>
          <Text style={styles.miniTitle} numberOfLines={1}>{song?.title ?? 'Nothing playing'}</Text>
          <RemotePlayingOnLabel deviceName={device.name} />
        </View>
      </View>
      <RemoteControl size={44} />
      <IconButton
        icon={device.isPlaying ? 'pause' : 'play'}
        label={device.isPlaying ? `Pause ${device.name}` : `Play on ${device.name}`}
        onPress={onTogglePlay}
        size={44}
        iconSize={24}
        disabled={song === null}
      />
    </View>
  )
}
