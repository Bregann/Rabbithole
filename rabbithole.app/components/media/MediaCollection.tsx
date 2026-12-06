import { useTabSwipe } from '@/context/tabSwipeContext'
import { useResponsive } from '@/hooks/ui/useResponsive'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeCommonStyles } from '@/styles/commonStyles'
import { Children, ReactNode, useState } from 'react'
import { LayoutChangeEvent, ScrollView, View } from 'react-native'

interface MediaCollectionProps {
  children: ReactNode
  /** Phone layout: a horizontal shelf instead of wrapping rows */
  shelfOnPhone?: boolean
  /** Wide layout: show only the tiles that fit on one row, so a short shelf never leaves the row half empty */
  singleRow?: boolean
}

const MIN_TILE_WIDTH = 140
const COLUMN_GAP = 20
export const SHELF_TILE_WIDTH = 134

/**
 * The canvas's `repeat(auto-fill, minmax(140px, 1fr))` grid: as many columns as fit, stretched to fill the row.
 * On a phone, sections that scroll sideways get a shelf instead.
 */
export default function MediaCollection({ children, shelfOnPhone, singleRow }: MediaCollectionProps) {
  const styles = useThemedStyles(makeCommonStyles)
  const { isDesktop } = useResponsive()
  const [width, setWidth] = useState(0)
  const { lockSwipe, unlockSwipe } = useTabSwipe()

  if (!isDesktop && shelfOnPhone) {
    return (
      // While a finger is on the shelf, the tab pager's swipe is off so the shelf gets the sideways drag.
      // A drag that starts cancels the touch, so the drag events keep the lock until the finger lifts
      <ScrollView
        horizontal
        showsHorizontalScrollIndicator={false}
        contentContainerStyle={styles.shelf}
        onTouchStart={lockSwipe}
        onTouchEnd={unlockSwipe}
        onTouchCancel={unlockSwipe}
        onScrollBeginDrag={lockSwipe}
        onScrollEndDrag={unlockSwipe}
      >
        {children}
      </ScrollView>
    )
  }

  const columns = Math.max(2, Math.floor((width + COLUMN_GAP) / (MIN_TILE_WIDTH + COLUMN_GAP)))
  const tileWidth = width > 0 ? (width - COLUMN_GAP * (columns - 1)) / columns : 0
  const tiles = singleRow ? Children.toArray(children).slice(0, columns) : children

  return (
    <View style={styles.grid} onLayout={(event: LayoutChangeEvent) => setWidth(event.nativeEvent.layout.width)}>
      {width > 0 && Children.map(tiles, (child) => <View style={{ width: tileWidth }}>{child}</View>)}
    </View>
  )
}
