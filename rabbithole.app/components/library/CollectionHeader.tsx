import Cover from '@/components/common/Cover'
import { IconName } from '@/components/common/Icon'
import TagLink from '@/components/common/TagLink'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeLibraryStyles } from '@/styles/libraryStyles'
import { ReactNode } from 'react'
import { Pressable, Text, View } from 'react-native'

export interface CollectionLink {
  key: string
  label: string
  accessibilityLabel: string
  onPress: () => void
}

interface CollectionHeaderProps {
  kicker: string
  title: string
  subtitle?: string
  onSubtitlePress?: () => void
  meta: string
  /** Small links under the meta, e.g. an album's genres and year */
  links?: CollectionLink[]
  coverArtId: string | null
  /** A picture from elsewhere (Lidarr's artist art), when there's no Navidrome cover art */
  imageUrl?: string | null
  round?: boolean
  fallbackIcon?: IconName
  compact: boolean
  /** Play / shuffle / edit buttons */
  children: ReactNode
}

/** The top of an album, artist or playlist page */
export default function CollectionHeader({ kicker, title, subtitle, onSubtitlePress, meta, links, coverArtId, imageUrl, round, fallbackIcon, compact, children }: CollectionHeaderProps) {
  const styles = useThemedStyles(makeLibraryStyles)
  const coverSize = compact ? 220 : 232

  return (
    <View style={[styles.collectionHeader, compact && styles.collectionHeaderCompact]}>
      <Cover coverArtId={coverArtId} imageUrl={imageUrl} size={coverSize} requestSize={600} radius={round ? coverSize / 2 : 6} fallbackIcon={fallbackIcon} />
      <View style={[styles.collectionText, compact && styles.collectionTextCompact]}>
        <Text style={styles.kicker}>{kicker}</Text>
        <Text style={[styles.collectionTitle, compact && styles.collectionTitleCompact]} accessibilityRole="header">{title}</Text>
        {subtitle !== undefined && (
          <Pressable onPress={onSubtitlePress} disabled={onSubtitlePress === undefined} accessibilityRole={onSubtitlePress ? 'link' : 'text'}>
            <Text style={styles.collectionSubtitle}>{subtitle}</Text>
          </Pressable>
        )}
        <Text style={styles.collectionMeta}>{meta}</Text>
        {links !== undefined && links.length > 0 && (
          <View style={[styles.collectionLinks, compact && styles.collectionLinksCompact]}>
            {links.map((link) => <TagLink key={link.key} label={link.label} accessibilityLabel={link.accessibilityLabel} onPress={link.onPress} />)}
          </View>
        )}
        <View style={[styles.collectionActions, compact && styles.collectionActionsCompact]}>{children}</View>
      </View>
    </View>
  )
}
