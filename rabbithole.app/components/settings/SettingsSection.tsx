import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeSettingsStyles } from '@/styles/settingsStyles'
import { ReactNode } from 'react'
import { Text, View } from 'react-native'

interface SettingsSectionProps {
  title: string
  children: ReactNode
}

export default function SettingsSection({ title, children }: SettingsSectionProps) {
  const styles = useThemedStyles(makeSettingsStyles)

  return (
    <View style={styles.section}>
      <Text style={styles.sectionTitle} accessibilityRole="header">{title}</Text>
      {children}
    </View>
  )
}
