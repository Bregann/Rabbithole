import Icon, { IconName } from '@/components/common/Icon'
import { useTheme } from '@/context/themeContext'
import { coverArtUrl, mediaHeaders } from '@/helpers/api/mediaUrls'
import { useDownloadedCover } from '@/hooks/downloads/useDownloadedCover'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeCommonStyles } from '@/styles/commonStyles'
import { Image } from 'expo-image'
import { useState } from 'react'
import { StyleProp, Text, View, ViewStyle } from 'react-native'

interface CoverProps {
  coverArtId: string | null
  /** An image from elsewhere (e.g. the Cover Art Archive), used when there's no Navidrome cover art */
  imageUrl?: string | null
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

export default function Cover({ coverArtId, imageUrl, size, requestSize, radius = 4, badge, fallbackIcon = 'disc', style }: CoverProps) {
  const styles = useThemedStyles(makeCommonStyles)
  const { theme } = useTheme()
  // Keyed on the address, not the cover: a server load that failed offline mustn't hide the downloaded copy once it's ready
  const [failedUri, setFailedUri] = useState<string | null>(null)
  const downloadedCover = useDownloadedCover(coverArtId)
  const pixelSize = requestSize ?? (size !== undefined ? size * 2 : 300)
  const imageKey = coverArtId ?? imageUrl ?? null
  const source = downloadedCover !== null
    ? { uri: downloadedCover }
    : coverArtId !== null
      ? { uri: coverArtUrl(coverArtId, pixelSize), headers: mediaHeaders() }
      : { uri: imageUrl ?? '' }
  const showImage = imageKey !== null && failedUri !== source.uri
  const dimensions = size !== undefined ? { width: size, height: size } : { width: '100%' as const, aspectRatio: 1 }

  return (
    <View style={[styles.cover, dimensions, { borderRadius: radius }, style]}>
      <Icon name={fallbackIcon} size={Math.max(16, Math.min(48, (size ?? 140) * 0.3))} colour={theme.colours.faint} />
      {showImage && (
        <Image
          source={source}
          style={styles.coverImage}
          contentFit="cover"
          transition={120}
          cachePolicy="memory-disk"
          recyclingKey={imageKey}
          onError={() => setFailedUri(source.uri)}
          accessibilityIgnoresInvertColors
          // Decorative: a cover always sits beside its title, so screen readers skip it (an empty alt on the web)
          accessible={false}
          accessibilityLabel=""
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
