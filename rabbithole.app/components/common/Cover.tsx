import Icon, { IconName } from '@/components/common/Icon'
import { useTheme } from '@/context/themeContext'
import { coverArtUrl, mediaHeaders } from '@/helpers/api/mediaUrls'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeCommonStyles } from '@/styles/commonStyles'
import { Image } from 'expo-image'
import { useState } from 'react'
import { StyleProp, Text, View, ViewStyle } from 'react-native'

interface CoverProps {
  coverArtId: string | null
  /** Drawn size; omit to fill the parent's width (square) */
  size?: number
  /** The size to request from the server when the drawn size isn't fixed */
  requestSize?: number
  radius?: number
  badge?: string
  /** Shown when there's no art */
  fallbackIcon?: IconName
  style?: StyleProp<ViewStyle>
}

export default function Cover({ coverArtId, size, requestSize, radius = 4, badge, fallbackIcon = 'disc', style }: CoverProps) {
  const styles = useThemedStyles(makeCommonStyles)
  const { theme } = useTheme()
  const [failedId, setFailedId] = useState<string | null>(null)
  const pixelSize = requestSize ?? (size !== undefined ? size * 2 : 300)
  const showImage = coverArtId !== null && failedId !== coverArtId
  const dimensions = size !== undefined ? { width: size, height: size } : { width: '100%' as const, aspectRatio: 1 }

  return (
    <View style={[styles.cover, dimensions, { borderRadius: radius }, style]}>
      <Icon name={fallbackIcon} size={Math.max(16, Math.min(48, (size ?? 140) * 0.3))} colour={theme.colours.faint} />
      {showImage && (
        <Image
          source={{ uri: coverArtUrl(coverArtId, pixelSize), headers: mediaHeaders() }}
          style={styles.coverImage}
          contentFit="cover"
          transition={120}
          cachePolicy="memory-disk"
          recyclingKey={coverArtId}
          onError={() => setFailedId(coverArtId)}
          accessibilityIgnoresInvertColors
        />
      )}
      {badge !== undefined && (
        <View style={styles.coverBadge}>
          <Text style={styles.coverBadgeLabel}>{badge}</Text>
        </View>
      )}
    </View>
  )
}
