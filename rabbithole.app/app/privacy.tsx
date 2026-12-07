import BackButton from '@/components/library/BackButton'
import PolicySectionBlock from '@/components/privacy/PolicySectionBlock'
import { privacyPolicySections, privacyPolicyUpdated } from '@/constants/privacyPolicy'
import { usePagePadding } from '@/hooks/ui/usePagePadding'
import { useResponsive } from '@/hooks/ui/useResponsive'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makePageStyles } from '@/styles/pageStyles'
import { makePrivacyStyles } from '@/styles/privacyStyles'
import { ScrollView, Text, View } from 'react-native'

/** Public (signed in or not): Google Play links here, and Settings and the sign-in page link to it */
export default function PrivacyScreen() {
  const styles = useThemedStyles(makePageStyles)
  const privacyStyles = useThemedStyles(makePrivacyStyles)
  const { isDesktop } = useResponsive()
  const padding = usePagePadding()

  return (
    <ScrollView style={styles.screen} contentContainerStyle={[styles.page, styles.pageCompact, privacyStyles.content, padding]}>
      <BackButton />
      <View style={styles.sectionCompact}>
        <Text style={[styles.title, !isDesktop && styles.titleCompact]} accessibilityRole="header">Privacy policy</Text>
        <Text style={privacyStyles.updated}>{`LAST UPDATED ${privacyPolicyUpdated.toUpperCase()}`}</Text>
      </View>
      {privacyPolicySections.map((section) => (
        <PolicySectionBlock key={section.title} section={section} />
      ))}
    </ScrollView>
  )
}
