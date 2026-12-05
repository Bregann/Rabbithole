import { SETTLE_SPRING } from '@/constants/motion'
import { ReactNode } from 'react'
import { StyleProp, ViewStyle } from 'react-native'
import { GestureDetector, usePanGesture } from 'react-native-gesture-handler'
import Animated, { useAnimatedStyle, useSharedValue, withSpring } from 'react-native-reanimated'
import { scheduleOnRN } from 'react-native-worklets'

interface SheetSwipeAreaProps {
  children: ReactNode
  /** Swipe down: the whole sheet follows the finger */
  onSwipeDown: () => void
  /** Swipe up; omit to only give a little under the finger */
  onSwipeUp?: () => void
  /** False while something on top (e.g. the queue sheet) handles its own swipes */
  enabled?: boolean
  style?: StyleProp<ViewStyle>
}

const SWIPE_DISTANCE = 100
const SWIPE_VELOCITY = 800
const ACTIVATE_OFFSET = 12
/** Upward drags give this much, so the sheet doesn't feel stuck */
const UP_RESISTANCE = 0.2

/**
 * A full-screen sheet's vertical swipes: down to dismiss it, up for an extra action.
 * A sideways move fails this gesture, so swipes and drags inside it (skipping, the seek bar) still work.
 */
export default function SheetSwipeArea({ children, onSwipeDown, onSwipeUp, enabled = true, style }: SheetSwipeAreaProps) {
  const offset = useSharedValue(0)
  const range: [number, number] = [-ACTIVATE_OFFSET, ACTIVATE_OFFSET]

  const pan = usePanGesture({
    enabled,
    activeOffsetY: range,
    failOffsetX: range,
    onUpdate: (event) => {
      'worklet'
      offset.value = event.translationY > 0 ? event.translationY : event.translationY * UP_RESISTANCE
    },
    onDeactivate: (event) => {
      'worklet'
      const flungSameWay = Math.sign(event.velocityY) === Math.sign(event.translationY)
      const swiped = !event.canceled && (Math.abs(event.translationY) > SWIPE_DISTANCE || (flungSameWay && Math.abs(event.velocityY) > SWIPE_VELOCITY))
      const action = event.translationY > 0 ? onSwipeDown : onSwipeUp

      if (swiped && action !== undefined) {
        scheduleOnRN(action)
      }

      offset.value = withSpring(0, SETTLE_SPRING)
    },
  })

  const animatedStyle = useAnimatedStyle(() => ({
    transform: [{ translateY: offset.value }],
  }))

  return (
    <GestureDetector gesture={pan}>
      <Animated.View style={[style, animatedStyle]}>{children}</Animated.View>
    </GestureDetector>
  )
}
