import { LyricsSource } from '@/interfaces/api/enums/LyricsSource'

export interface GetLyricsDto {
  source: LyricsSource
  /** Every line has a start time, so the app can follow along with the song */
  synced: boolean
  /** LRCLIB knows the song has no words */
  instrumental: boolean
  /** Empty when there are no lyrics. Blank lines are gaps (between verses, or an instrumental break) */
  lines: LyricsLineItem[]
}

export interface LyricsLineItem {
  /** Null unless the lyrics are synced */
  startMs: number | null
  text: string
}
