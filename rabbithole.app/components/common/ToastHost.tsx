import { AppNotification, notificationHelper } from '@/helpers/ui/notificationHelper'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeCommonStyles } from '@/styles/commonStyles'
import { useEffect, useState } from 'react'
import { Text, View } from 'react-native'

const TOAST_MS = 3500

/** Shows notificationHelper messages over everything for a few seconds */
export default function ToastHost() {
  const styles = useThemedStyles(makeCommonStyles)
  const [toasts, setToasts] = useState<AppNotification[]>([])

  useEffect(() => notificationHelper.subscribe((notification) => {
    setToasts((current) => [...current.slice(-2), notification])
    setTimeout(() => setToasts((current) => current.filter((toast) => toast.id !== notification.id)), TOAST_MS)
  }), [])

  return (
    <View style={styles.toastHost}>
      {toasts.map((toast) => (
        <View key={toast.id} style={styles.toast} accessibilityLiveRegion="polite">
          <View style={[styles.toastDot, toast.kind === 'error' && styles.toastDotError]} />
          <Text style={styles.toastLabel}>{toast.message}</Text>
        </View>
      ))}
    </View>
  )
}
