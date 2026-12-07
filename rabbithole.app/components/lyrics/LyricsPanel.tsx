import StateView from '@/components/common/StateView'
import LyricsMessage from '@/components/lyrics/LyricsMessage'
import PlainLyrics from '@/components/lyrics/PlainLyrics'
import SyncedLyrics from '@/components/lyrics/SyncedLyrics'
import { lyricsSourceLabels } from '@/helpers/ui/lyricsHelper'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { GetLyricsDto } from '@/interfaces/api/lyrics/GetLyricsDto'
import { makeLyricsStyles } from '@/styles/lyricsStyles'
import { View } from 'react-native'

interface LyricsPanelProps {
  /** Undefined while loading */
  lyrics: GetLyricsDto | undefined
  isError: boolean
  /** Takes the artwork's place, so it's the artwork's height */
  height: number
  large: boolean
  onRetry: () => void
  onSeek: (_seconds: number) => void
}

export default function LyricsPanel({ lyrics, isError, height, large, onRetry, onSeek }: LyricsPanelProps) {
  const styles = useThemedStyles(makeLyricsStyles)

  const content = () => {
    if (isError) {
      return <StateView kind="error" title="Couldn't load the lyrics" onRetry={onRetry} />
    }

    if (lyrics === undefined) {
      return <StateView kind="loading" />
    }

    if (lyrics.instrumental) {
      return <LyricsMessage title="Instrumental" message="No words in this one, just music." />
    }

    if (lyrics.lines.length === 0) {
      return <LyricsMessage title="No lyrics" message="There aren't any lyrics for this song yet." />
    }

    const sourceLabel = lyricsSourceLabels[lyrics.source]

    return lyrics.synced
      ? <SyncedLyrics lines={lyrics.lines} sourceLabel={sourceLabel} height={height} large={large} onSeek={onSeek} />
      : <PlainLyrics lines={lyrics.lines} sourceLabel={sourceLabel} large={large} />
  }

  return <View style={[styles.panel, { height }]}>{content()}</View>
}
