import { minutesLabel, peakIndex } from '@/helpers/ui/wrapUpHelper'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeWrapUpStyles } from '@/styles/wrapUpStyles'
import { useState } from 'react'
import { Pressable, Text, View } from 'react-native'

interface WrapUpBarChartProps {
  title: string
  /** Minutes in each slot */
  values: number[]
  /** Short labels under the bars ("J", "00"); blank ones are skipped */
  labels: string[]
  /** What each slot is called in the readout ("March", "8pm") */
  names: string[]
  height: number
}

/**
 * One series of columns from a single baseline: neutral bars with the peak in the accent. The readout above names the
 * peak, or whichever bar is hovered or tapped, so every value can be read without colour. A tap pins its bar until it's
 * tapped again; hovering shows a bar without pinning it (a click comes after a hover, so one state for both undid it).
 */
export default function WrapUpBarChart({ title, values, labels, names, height }: WrapUpBarChartProps) {
  const styles = useThemedStyles(makeWrapUpStyles)
  const [pinned, setPinned] = useState<number | null>(null)
  const [hovered, setHovered] = useState<number | null>(null)
  const peak = peakIndex(values)
  const max = peak === null ? 0 : values[peak]
  const selected = hovered ?? pinned
  const shown = selected ?? peak

  return (
    <View style={styles.chart}>
      <View style={styles.chartTitleRow}>
        <Text style={styles.chartTitle}>{title}</Text>
        {shown !== null && <Text style={styles.chartReadout}>{`${names[shown].toUpperCase()} · ${minutesLabel(values[shown])}`}</Text>}
      </View>
      <View style={[styles.chartPlot, { height }]}>
        {values.map((value, index) => (
          <Pressable
            key={index}
            style={[styles.chartSlot, { height }]}
            onPress={() => setPinned(pinned === index ? null : index)}
            onHoverIn={() => setHovered(index)}
            onHoverOut={() => setHovered(null)}
            accessibilityRole="button"
            accessibilityLabel={`${names[index]}: ${minutesLabel(value).toLowerCase()}`}
          >
            {value > 0 && (
              <View
                style={[
                  styles.chartBar,
                  { height: Math.max(2, Math.round((value / max) * height)) },
                  index === peak ? styles.chartBarPeak : index === selected && styles.chartBarSelected,
                ]}
              />
            )}
          </Pressable>
        ))}
      </View>
      <View style={styles.chartLabels} importantForAccessibility="no-hide-descendants" accessibilityElementsHidden>
        {labels.map((label, index) => <Text key={index} style={styles.chartLabel}>{label}</Text>)}
      </View>
    </View>
  )
}
