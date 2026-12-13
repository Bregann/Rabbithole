import Cover from '@/components/common/Cover'
import IconButton from '@/components/common/IconButton'
import RemoteControl from '@/components/remote/RemoteControl'
import RemotePlayingOnLabel from '@/components/remote/RemotePlayingOnLabel'
import RemoteSeekBar from '@/components/remote/RemoteSeekBar'
import VolumeControl from '@/components/player/VolumeControl'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { RemoteCommandType } from '@/interfaces/api/enums/RemoteCommandType'
import { RemoteDevice } from '@/interfaces/remote/RemoteDevice'
import { makePlayerStyles } from '@/styles/playerStyles'
import { useState } from 'react'
import { Text, View } from 'react-native'

interface RemotePlayerBarProps {
  device: RemoteDevice
  onCommand: (_type: RemoteCommandType, _options?: { positionSeconds?: number, volume?: number }) => void
}

/** The desktop player bar while controlling another device: its song, and controls that act on it */
export default function RemotePlayerBar({ device, onCommand }: RemotePlayerBarProps) {
  const styles = useThemedStyles(makePlayerStyles)
  // Follows the slider while dragging; the device is only told on release
  const [liveVolume, setLiveVolume] = useState<number | null>(null)
  const song = device.currentSong

  return (
    <View style={styles.bar} accessibilityLabel={`Player, controlling ${device.name}`}>
      <View style={styles.barNowPlaying}>
        <Cover coverArtId={song?.coverArtId ?? null} size={56} radius={3} />
        <View style={styles.songText}>
          {song === null
            ? <Text style={styles.nothingPlaying}>Nothing playing</Text>
            : (
              <>
                <Text style={styles.songTitle} numberOfLines={1}>{song.title}</Text>
                <Text style={styles.songArtist} numberOfLines={1}>{song.artistName}</Text>
              </>
            )}
          <RemotePlayingOnLabel deviceName={device.name} />
        </View>
      </View>
      <View style={styles.barCentre}>
        <View style={styles.transport}>
          <IconButton icon="previous" label="Previous" onPress={() => onCommand('Previous')} size={40} iconSize={20} disabled={song === null} />
          <IconButton
            icon={device.isPlaying ? 'pause' : 'play'}
            label={device.isPlaying ? 'Pause' : 'Play'}
            onPress={() => onCommand(device.isPlaying ? 'Pause' : 'Play')}
            variant="solid"
            size={44}
            iconSize={18}
            disabled={song === null}
          />
          <IconButton icon="next" label="Next" onPress={() => onCommand('Next')} size={40} iconSize={20} disabled={song === null} />
        </View>
        <RemoteSeekBar device={device} onSeek={(positionSeconds) => onCommand('Seek', { positionSeconds })} />
      </View>
      <View style={styles.barRight}>
        <RemoteControl />
        <VolumeControl
          volume={liveVolume ?? device.volume}
          onChanging={setLiveVolume}
          onChange={(volume) => {
            onCommand('SetVolume', { volume })
            setLiveVolume(null)
          }}
        />
      </View>
    </View>
  )
}
