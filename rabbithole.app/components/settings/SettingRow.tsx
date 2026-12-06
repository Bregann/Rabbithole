import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeSettingsStyles } from '@/styles/settingsStyles'
import { ReactNode } from 'react'
import { Text, View } from 'react-native'

interface SettingRowProps {
  label: string
  hint?: string
  /** Puts the control beside the label (switches) instead of underneath */
  inline?: boolean
  children: ReactNode
}

export default function SettingRow({ label, hint, inline, children }: SettingRowProps) {
  const styles = useThemedStyles(makeSettingsStyles)
  const text = (
    <View style={styles.rowText}>
      <Text style={styles.rowLabel}>{label}</Text>
      {hint !== undefined && <Text style={styles.rowHint}>{hint}</Text>}
    </View>
  )

  if (inline) {
    return (
      <View style={styles.rowInline}>
        {text}
        {children}
      </View>
    )
  }

  return (
    <View style={styles.row}>
      {text}
      {children}
    </View>
  )
}
