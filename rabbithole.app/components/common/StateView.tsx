import Button from '@/components/common/Button'
import { useTheme } from '@/context/themeContext'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeCommonStyles } from '@/styles/commonStyles'
import { ActivityIndicator, Text, View } from 'react-native'

interface StateViewProps {
  kind: 'loading' | 'error' | 'empty'
  title?: string
  message?: string
  onRetry?: () => void
}

/** Loading, error and empty states share one centred layout */
export default function StateView({ kind, title, message, onRetry }: StateViewProps) {
  const styles = useThemedStyles(makeCommonStyles)
  const { theme } = useTheme()

  if (kind === 'loading') {
    return (
      <View style={styles.stateContainer}>
        <ActivityIndicator color={theme.colours.accent} accessibilityLabel="Loading" />
      </View>
    )
  }

  return (
    <View style={styles.stateContainer}>
      <Text style={styles.stateTitle}>{title ?? (kind === 'error' ? 'That didn\'t load' : 'Nothing here yet')}</Text>
      {message !== undefined && <Text style={styles.stateMessage}>{message}</Text>}
      {onRetry !== undefined && <Button label="Try again" onPress={onRetry} />}
    </View>
  )
}
