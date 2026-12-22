import Button from '@/components/common/Button'
import Chip from '@/components/common/Chip'
import IconButton from '@/components/common/IconButton'
import TextField from '@/components/common/TextField'
import ModalSheet from '@/components/modals/ModalSheet'
import { formatSpeed, MAX_SPEED, MIN_SPEED, parseSpeed, PRESET_SPEEDS, stepSpeed } from '@/helpers/ui/speedHelper'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeCommonStyles } from '@/styles/commonStyles'
import { makePlayerStyles } from '@/styles/playerStyles'
import { useState } from 'react'
import { Text, View } from 'react-native'

interface SpeedModalProps {
  speed: number
  onChange: (_speed: number) => void
  onClose: () => void
}

/**
 * Picks the spoken-word speed: a common one in a tap, a nudge of 0.05 either way, or any speed typed in. Each change
 * applies straight away, so it can be heard while choosing. Mount it only while open
 */
export default function SpeedModal({ speed, onChange, onClose }: SpeedModalProps) {
  const common = useThemedStyles(makeCommonStyles)
  const styles = useThemedStyles(makePlayerStyles)
  const [typed, setTyped] = useState('')
  const typedSpeed = typed.trim() === '' ? null : parseSpeed(typed)
  const typedWrong = typed.trim() !== '' && typedSpeed === null

  const applyTyped = () => {
    if (typedSpeed !== null) {
      onChange(typedSpeed)
      setTyped('')
    }
  }

  return (
    <ModalSheet visible label="Playback speed" onClose={onClose}>
      <Text style={common.modalTitle}>Playback speed</Text>

      <View style={styles.speedStepper}>
        <IconButton icon="minus" label="Slower" variant="raised" onPress={() => onChange(stepSpeed(speed, -1))} disabled={speed <= MIN_SPEED} />
        <Text style={styles.speedValue} aria-live="polite">{formatSpeed(speed)}</Text>
        <IconButton icon="plus" label="Faster" variant="raised" onPress={() => onChange(stepSpeed(speed, 1))} disabled={speed >= MAX_SPEED} />
      </View>

      <View style={styles.speedPresets} accessibilityRole="toolbar" accessibilityLabel="Common speeds">
        {PRESET_SPEEDS.map((preset) => (
          <Chip key={preset} label={formatSpeed(preset)} active={Math.abs(preset - speed) < 0.001} onPress={() => onChange(preset)} />
        ))}
      </View>

      <View style={styles.speedCustom}>
        <View style={styles.speedCustomField}>
          <TextField
            label="Any speed"
            placeholder="e.g. 1.1"
            value={typed}
            onChangeText={setTyped}
            keyboardType="decimal-pad"
            returnKeyType="done"
            onSubmitEditing={applyTyped}
          />
        </View>
        <Button label="Set" onPress={applyTyped} disabled={typedSpeed === null} />
      </View>
      <Text style={[styles.speedHint, typedWrong && styles.speedHintError]}>
        {typedWrong ? `Enter a speed from ${MIN_SPEED} to ${MAX_SPEED}` : `Type any speed from ${formatSpeed(MIN_SPEED)} to ${formatSpeed(MAX_SPEED)}`}
      </Text>

      <View style={common.modalActions}>
        <Button label="Done" variant="primary" onPress={onClose} />
      </View>
    </ModalSheet>
  )
}
