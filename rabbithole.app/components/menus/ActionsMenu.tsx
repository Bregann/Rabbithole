import ContextMenu from '@/components/menus/ContextMenu'
import Cover from '@/components/common/Cover'
import { IconName } from '@/components/common/Icon'
import ModalSheet from '@/components/modals/ModalSheet'
import { useResponsive } from '@/hooks/ui/useResponsive'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { MenuAnchor } from '@/interfaces/MenuAnchor'
import { makeCommonStyles } from '@/styles/commonStyles'
import { ReactNode } from 'react'
import { Text, View } from 'react-native'

interface ActionsMenuProps {
  /** Set by a right-click: on the desktop layout the actions open as a small menu there instead of a sheet */
  anchor: MenuAnchor | null
  /** The sheet's header (the small menu has none) */
  title: string
  subtitle: string
  coverArtId: string | null
  round?: boolean
  fallbackIcon?: IconName
  onClose: () => void
  /** The menu items; `compact` is true for the small right-click menu */
  children: (_compact: boolean) => ReactNode
}

/** The shell around a set of actions: a menu at the pointer after a right-click on desktop, otherwise a sheet */
export default function ActionsMenu({ anchor, title, subtitle, coverArtId, round, fallbackIcon, onClose, children }: ActionsMenuProps) {
  const styles = useThemedStyles(makeCommonStyles)
  const { isDesktop } = useResponsive()

  if (anchor !== null && isDesktop) {
    return <ContextMenu anchor={anchor} onClose={onClose}><View accessibilityRole="menu" accessibilityLabel={title}>{children(true)}</View></ContextMenu>
  }

  return (
    <ModalSheet visible label={title} onClose={onClose}>
      <View style={styles.menuHeader}>
        <Cover coverArtId={coverArtId} size={48} radius={round ? 24 : 3} fallbackIcon={fallbackIcon} />
        <View style={styles.trackText}>
          <Text style={styles.listRowTitle} numberOfLines={1}>{title}</Text>
          <Text style={styles.trackArtist} numberOfLines={1}>{subtitle}</Text>
        </View>
      </View>
      <View accessibilityRole="menu" accessibilityLabel={title}>{children(false)}</View>
    </ModalSheet>
  )
}
