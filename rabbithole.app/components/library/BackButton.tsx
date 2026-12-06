import IconButton from '@/components/common/IconButton'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makePageStyles } from '@/styles/pageStyles'
import { useRouter } from 'expo-router'
import { View } from 'react-native'

/** Back to wherever you came from, or Home after a deep link */
export default function BackButton() {
  const styles = useThemedStyles(makePageStyles)
  const router = useRouter()

  return (
    <View style={styles.backRow}>
      <IconButton
        icon="chevronLeft"
        label="Back"
        iconSize={24}
        onPress={() => (router.canGoBack() ? router.back() : router.navigate('/'))}
      />
    </View>
  )
}
