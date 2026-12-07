import LyricsLine from '@/components/lyrics/LyricsLine'
import { usePlayerProgress } from '@/context/playerContext'
import { activeLyricsLine } from '@/helpers/ui/lyricsHelper'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { LyricsLineItem } from '@/interfaces/api/lyrics/GetLyricsDto'
import { makeLyricsStyles } from '@/styles/lyricsStyles'
import { ComponentRef, RefObject, useEffect, useRef } from 'react'
import { Text } from 'react-native'
import { ScrollView } from 'react-native-gesture-handler'

interface SyncedLyricsProps {
  lines: LyricsLineItem[]
  sourceLabel: string
  height: number
  large: boolean
  onSeek: (_seconds: number) => void
}

type Timer = ReturnType<typeof setTimeout> | undefined

// After someone scrolls the lyrics themselves, leave them be this long before following the song again
const FOLLOW_AGAIN_MS = 4000
// Scroll events this soon after we scroll are ours, not the listener's
const OWN_SCROLL_MS = 700

/** Sets the flag now and clears it after a while; starting again restarts the wait */
const raiseFor = (flag: RefObject<boolean>, timer: RefObject<Timer>, value: boolean, ms: number) => {
  flag.current = value
  clearTimeout(timer.current)
  timer.current = setTimeout(() => {
    flag.current = !value
  }, ms)
}

/**
 * Lyrics that follow the song: the current line lights up and sits a third of the way down. Tap a line to jump to it.
 * The only part of the lyrics that re-renders with playback progress.
 */
export default function SyncedLyrics({ lines, sourceLabel, height, large, onSeek }: SyncedLyricsProps) {
  const styles = useThemedStyles(makeLyricsStyles)
  const { position } = usePlayerProgress()
  const active = activeLyricsLine(lines, position)
  const scrollRef = useRef<ComponentRef<typeof ScrollView>>(null)
  const lineTops = useRef<number[]>([])
  const placed = useRef(false)
  const following = useRef(true)
  const followTimer = useRef<Timer>(undefined)
  const ownScroll = useRef(false)
  const ownScrollTimer = useRef<Timer>(undefined)

  useEffect(() => {
    const top = lineTops.current[Math.max(active, 0)]

    if (top === undefined || !following.current) {
      return
    }

    raiseFor(ownScroll, ownScrollTimer, true, OWN_SCROLL_MS)
    scrollRef.current?.scrollTo({ y: Math.max(0, top - height / 3), animated: true })
  }, [active, height])

  useEffect(() => () => {
    clearTimeout(followTimer.current)
    clearTimeout(ownScrollTimer.current)
  }, [])

  return (
    <ScrollView
      ref={scrollRef}
      style={styles.scroll}
      contentContainerStyle={[styles.content, { paddingTop: 8, paddingBottom: height / 2 }]}
      showsVerticalScrollIndicator={false}
      scrollEventThrottle={100}
      onScroll={() => {
        if (!ownScroll.current) {
          raiseFor(following, followTimer, false, FOLLOW_AGAIN_MS)
        }
      }}
    >
      {lines.map((line, index) => (
        <LyricsLine
          key={`${index}-${line.startMs}`}
          text={line.text}
          state={index === active ? 'active' : index < active ? 'past' : 'upcoming'}
          large={large}
          onLayout={(event) => {
            const top = event.nativeEvent.layout.y
            lineTops.current[index] = top

            // Opened part way through the song: start at the current line rather than scrolling down to it
            if (!placed.current && index === Math.max(active, 0)) {
              placed.current = true
              raiseFor(ownScroll, ownScrollTimer, true, OWN_SCROLL_MS)
              scrollRef.current?.scrollTo({ y: Math.max(0, top - height / 3), animated: false })
            }
          }}
          onPress={() => {
            clearTimeout(followTimer.current)
            following.current = true
            onSeek((line.startMs ?? 0) / 1000)
          }}
        />
      ))}
      {sourceLabel.length > 0 && <Text style={styles.footer}>{sourceLabel}</Text>}
    </ScrollView>
  )
}
