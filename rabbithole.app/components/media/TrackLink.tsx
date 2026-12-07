import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeCommonStyles } from '@/styles/commonStyles'
import { Pressable, StyleProp, Text, TextStyle } from 'react-native'

interface TrackLinkProps {
  label: string
  /** trackArtist or trackAlbum: the link keeps the row's text style and underlines on hover */
  textStyle: StyleProp<TextStyle>
  /** Omit for plain text, e.g. a song with no album id */
  onPress?: () => void
}

/** An artist or album name in a track row that opens its page. Only the name is clickable, not the space beside it */
export default function TrackLink({ label, textStyle, onPress }: TrackLinkProps) {
  const styles = useThemedStyles(makeCommonStyles)

  if (onPress === undefined) {
    return <Text style={textStyle} numberOfLines={1}>{label}</Text>
  }

  return (
    <Pressable onPress={onPress} accessibilityRole="link" accessibilityLabel={`Go to ${label}`} style={styles.trackLink}>
      {({ hovered }) => (
        <Text style={[textStyle, hovered && styles.trackLinkHovered]} numberOfLines={1}>{label}</Text>
      )}
    </Pressable>
  )
}
