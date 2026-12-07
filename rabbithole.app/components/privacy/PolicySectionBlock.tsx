import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { PolicySection } from '@/interfaces/privacy/PolicySection'
import { makePrivacyStyles } from '@/styles/privacyStyles'
import { Text, View } from 'react-native'

interface PolicySectionBlockProps {
  section: PolicySection
}

export default function PolicySectionBlock({ section }: PolicySectionBlockProps) {
  const styles = useThemedStyles(makePrivacyStyles)

  return (
    <View style={styles.section}>
      <Text style={styles.heading} accessibilityRole="header">{section.title}</Text>
      {section.paragraphs.map((paragraph) => (
        <Text key={paragraph} style={styles.paragraph}>{paragraph}</Text>
      ))}
    </View>
  )
}
