import { SETTLE_SPRING } from '@/constants/motion'
import IconButton from '@/components/common/IconButton'
import QueueContent from '@/components/player/QueueContent'
import { useTheme } from '@/context/themeContext'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { SongItem } from '@/interfaces/api/shared/SongItem'
import { makePlayerStyles } from '@/styles/playerStyles'
import { useEffect } from 'react'
import { BackHandler, Pressable, ScrollView, Text, View, useWindowDimensions } from 'react-native'
import { GestureDetector, usePanGesture } from 'react-native-gesture-handler'
import Animated, { interpolate, useAnimatedStyle, useSharedValue, withSpring, withTiming } from 'react-native-reanimated'
import { useSafeAreaInsets } from 'react-native-safe-area-context'
import { scheduleOnRN } from 'react-native-worklets'

interface QueueSheetProps {
  currentSong: SongItem | null
  upcoming: SongItem[]
  /** Queue index of upcoming[0] */
  upcomingStart: number
  onPlayAt: (_index: number) => void
  onRemoveAt: (_index: number) => void
  onClear: () => void
  /** Called once the sheet has slid away */
  onClose: () => void
}

const SWIPE_DISTANCE = 100
const SWIPE_VELOCITY = 800
const ACTIVATE_OFFSET = 12
const CLOSE_DURATION_MS = 220
/** Room left above the sheet, so the player shows behind it */
const TOP_GAP = 56

/**
 * The phone's queue: slides up over the player. Drag the handle or header down, tap behind it, press the close
 * button or Back to close it. The list scrolls by itself, so drags on it scroll rather than close.
 */
export default function QueueSheet({ onClose, ...content }: QueueSheetProps) {
  const styles = useThemedStyles(makePlayerStyles)
  const { theme } = useTheme()
  const insets = useSafeAreaInsets()
  const { height } = useWindowDimensions()
  const offset = useSharedValue(height)

  useEffect(() => {
    offset.set(withSpring(0, SETTLE_SPRING))
  }, [offset])

  const slideOut = () => {
    'worklet'
    offset.set(withTiming(height, { duration: CLOSE_DURATION_MS }, (finished) => {
      'worklet'
      if (finished) {
        scheduleOnRN(onClose)
      }
    }))
  }

  // Android's Back closes the sheet before the player
  useEffect(() => {
    const subscription = BackHandler.addEventListener('hardwareBackPress', () => {
      slideOut()
      return true
    })

    return () => subscription.remove()
  })

  const range: [number, number] = [-ACTIVATE_OFFSET, ACTIVATE_OFFSET]
  const pan = usePanGesture({
    activeOffsetY: range,
    failOffsetX: range,
    onUpdate: (event) => {
      'worklet'
      offset.set(Math.max(0, event.translationY))
    },
    onDeactivate: (event) => {
      'worklet'
      if (!event.canceled && (event.translationY > SWIPE_DISTANCE || event.velocityY > SWIPE_VELOCITY)) {
        slideOut()
      } else {
        offset.set(withSpring(0, SETTLE_SPRING))
      }
    },
  })

  const sheetStyle = useAnimatedStyle(() => ({ transform: [{ translateY: offset.get() }] }))
  const backdropStyle = useAnimatedStyle(() => ({ opacity: interpolate(offset.get(), [0, height], [1, 0]) }))

  return (
    <View style={styles.queueSheetLayer}>
      <Animated.View style={[styles.queueSheetBackdrop, backdropStyle]}>
        {/* Tap behind the sheet to close it; screen readers have the close button */}
        <Pressable style={styles.queueSheetBackdropPress} onPress={() => slideOut()} accessible={false} />
      </Animated.View>
      <Animated.View style={[styles.queueSheet, { top: insets.top + TOP_GAP }, sheetStyle]} accessibilityLabel="Queue">
        <GestureDetector gesture={pan}>
          <View style={styles.queueSheetTop}>
            <View style={styles.upNextHandle} />
            <View style={styles.queueHeader}>
              <Text style={styles.queueTitle}>Queue</Text>
              <IconButton icon="chevronDown" label="Close queue" onPress={() => slideOut()} size={36} iconSize={20} colour={theme.colours.muted} />
            </View>
          </View>
        </GestureDetector>
        <ScrollView contentContainerStyle={[styles.queueSheetContent, { paddingBottom: insets.bottom + 16 }]}>
          <QueueContent {...content} />
        </ScrollView>
      </Animated.View>
    </View>
  )
}
