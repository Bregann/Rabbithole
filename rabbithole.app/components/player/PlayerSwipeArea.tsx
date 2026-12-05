import { SETTLE_SPRING } from '@/constants/motion'
import { ReactNode } from 'react'
import { StyleProp, ViewStyle } from 'react-native'
import { GestureDetector, usePanGesture } from 'react-native-gesture-handler'
import Animated, { useAnimatedStyle, useSharedValue, withSpring } from 'react-native-reanimated'
import { scheduleOnRN } from 'react-native-worklets'

interface PlayerSwipeAreaProps {
  children: ReactNode
  /** Swipe left */
  onNext: () => void
  /** Swipe right */
  onPrevious: () => void
  /** Omit to leave vertical swipes to the page (scrolling) */
  onSwipeUp?: () => void
  onSwipeDown?: () => void
  style?: StyleProp<ViewStyle>
}

/** How far, or how fast, a swipe has to go to count */
const SWIPE_DISTANCE = 80
const SWIPE_VELOCITY = 700
/** Movement before the swipe takes over */
const ACTIVATE_OFFSET = 12
/** A direction with no action still gives under the finger a little, so it doesn't feel stuck */
const RESISTANCE = 0.15

const AXIS_NONE = 0
const AXIS_X = 1
const AXIS_Y = 2

/**
 * The player's swipes: left for the next song, right for the previous one, and optionally up and down.
 * The first direction the finger moves picks the axis; the content follows the finger and springs back.
 */
export default function PlayerSwipeArea({ children, onNext, onPrevious, onSwipeUp, onSwipeDown, style }: PlayerSwipeAreaProps) {
  const axis = useSharedValue(AXIS_NONE)
  const offsetX = useSharedValue(0)
  const offsetY = useSharedValue(0)
  const vertical = onSwipeUp !== undefined || onSwipeDown !== undefined
  const range: [number, number] = [-ACTIVATE_OFFSET, ACTIVATE_OFFSET]

  // No spread in this object: the worklets Babel plugin can't workletize the callbacks of a spread config
  const pan = usePanGesture({
    activeOffsetX: range,
    // Without vertical actions, a vertical move fails the swipe so the page can scroll
    activeOffsetY: vertical ? range : undefined,
    failOffsetY: vertical ? undefined : range,
    onActivate: (event) => {
      'worklet'
      axis.value = Math.abs(event.translationX) >= Math.abs(event.translationY) ? AXIS_X : AXIS_Y
    },
    onUpdate: (event) => {
      'worklet'
      if (axis.value === AXIS_X) {
        offsetX.value = event.translationX
      } else if (axis.value === AXIS_Y) {
        const hasAction = event.translationY > 0 ? onSwipeDown !== undefined : onSwipeUp !== undefined
        offsetY.value = hasAction ? event.translationY : event.translationY * RESISTANCE
      }
    },
    onDeactivate: (event) => {
      'worklet'
      const onX = axis.value === AXIS_X
      const translation = onX ? event.translationX : event.translationY
      const velocity = onX ? event.velocityX : event.velocityY
      const flungSameWay = Math.sign(velocity) === Math.sign(translation)
      const swiped = !event.canceled && (Math.abs(translation) > SWIPE_DISTANCE || (flungSameWay && Math.abs(velocity) > SWIPE_VELOCITY))

      if (swiped) {
        const action = onX
          ? (translation < 0 ? onNext : onPrevious)
          : (translation < 0 ? onSwipeUp : onSwipeDown)

        if (action !== undefined) {
          scheduleOnRN(action)
        }
      }

      axis.value = AXIS_NONE
      offsetX.value = withSpring(0, SETTLE_SPRING)
      offsetY.value = withSpring(0, SETTLE_SPRING)
    },
  })

  const animatedStyle = useAnimatedStyle(() => ({
    transform: [{ translateX: offsetX.value }, { translateY: offsetY.value }],
    opacity: 1 - Math.min(Math.max(Math.abs(offsetX.value), Math.abs(offsetY.value)) / 400, 0.4),
  }))

  return (
    <GestureDetector gesture={pan}>
      <Animated.View style={[style, animatedStyle]}>{children}</Animated.View>
    </GestureDetector>
  )
}
