import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makePlayerStyles } from '@/styles/playerStyles'
import { useState } from 'react'
import { GestureResponderEvent, LayoutChangeEvent, View } from 'react-native'

interface SliderProps {
  /** 0–1 */
  value: number
  /** 0–1, drawn behind the fill (how much of the song is saved on the device) */
  secondaryValue?: number
  knobSize?: number
  /** 'accent' for seek bars, 'text' for volume */
  fill?: 'accent' | 'text'
  label: string
  onChange: (_value: number) => void
  /** Called while dragging, before onChange on release */
  onChanging?: (_value: number) => void
}

const clamp = (value: number) => Math.min(1, Math.max(0, value))

/** A tap-or-drag track built on the responder system, so it works with a mouse and a finger */
export default function Slider({ value, secondaryValue, knobSize = 12, fill = 'accent', label, onChange, onChanging }: SliderProps) {
  const styles = useThemedStyles(makePlayerStyles)
  const [width, setWidth] = useState(0)
  const [left, setLeft] = useState(0)
  const [dragValue, setDragValue] = useState<number | null>(null)
  const shown = clamp(dragValue ?? value)

  const valueAt = (event: GestureResponderEvent, trackLeft: number) =>
    width > 0 ? clamp((event.nativeEvent.pageX - trackLeft) / width) : 0

  const update = (next: number) => {
    setDragValue(next)
    onChanging?.(next)
  }

  return (
    <View
      style={styles.slider}
      onLayout={(event: LayoutChangeEvent) => setWidth(event.nativeEvent.layout.width)}
      accessibilityRole="adjustable"
      accessibilityLabel={label}
      // The aria props, not accessibilityValue: React Native Web leaves accessibilityValue off the page
      aria-valuemin={0}
      aria-valuemax={100}
      aria-valuenow={Math.round(shown * 100)}
      onStartShouldSetResponder={() => true}
      onMoveShouldSetResponder={() => true}
      onResponderTerminationRequest={() => false}
      onResponderGrant={(event) => {
        // The children ignore touches, so locationX is measured from this view
        const trackLeft = event.nativeEvent.pageX - event.nativeEvent.locationX
        setLeft(trackLeft)
        update(valueAt(event, trackLeft))
      }}
      onResponderMove={(event) => update(valueAt(event, left))}
      onResponderRelease={(event) => {
        onChange(valueAt(event, left))
        setDragValue(null)
      }}
    >
      <View style={[styles.sliderTrack, fill === 'text' && styles.sliderTrackStrong]} pointerEvents="none">
        {secondaryValue !== undefined && <View style={[styles.sliderBuffered, { width: `${clamp(secondaryValue) * 100}%` }]} />}
        <View style={[styles.sliderFill, fill === 'text' && styles.sliderFillText, { width: `${shown * 100}%` }]} />
        {fill === 'accent' && (
          <View
            style={[styles.sliderKnob, {
              width: knobSize,
              height: knobSize,
              borderRadius: knobSize / 2,
              top: (4 - knobSize) / 2,
              left: shown * width - knobSize / 2,
            }]}
          />
        )}
      </View>
    </View>
  )
}
