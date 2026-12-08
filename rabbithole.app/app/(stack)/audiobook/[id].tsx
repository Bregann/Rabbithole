import AudiobookProgress from '@/components/audiobooks/AudiobookProgress'
import ChapterList from '@/components/audiobooks/ChapterList'
import Button from '@/components/common/Button'
import SectionHeader from '@/components/common/SectionHeader'
import StateView from '@/components/common/StateView'
import BackButton from '@/components/library/BackButton'
import CollectionHeader from '@/components/library/CollectionHeader'
import { usePlayer, usePlayerProgress } from '@/context/playerContext'
import { ApiError } from '@/helpers/api/apiError'
import { audiobookQuery } from '@/helpers/api/queryHelper'
import {
  audiobookMeta, audiobookPlayLabel, audiobookProgressFraction, audiobookProgressLabel, currentChapterIndex,
} from '@/helpers/ui/audiobookHelper'
import { useAudiobookActions } from '@/hooks/audiobooks/useAudiobookActions'
import { usePagePadding } from '@/hooks/ui/usePagePadding'
import { useResponsive } from '@/hooks/ui/useResponsive'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeAudiobookStyles } from '@/styles/audiobookStyles'
import { makePageStyles } from '@/styles/pageStyles'
import { useQuery } from '@tanstack/react-query'
import { useLocalSearchParams } from 'expo-router'
import { ScrollView, Text, View } from 'react-native'

export default function AudiobookScreen() {
  const styles = useThemedStyles(makePageStyles)
  const bookStyles = useThemedStyles(makeAudiobookStyles)
  const { id } = useLocalSearchParams<{ id: string }>()
  const audiobookId = Number(id)
  const { isDesktop } = useResponsive()
  const padding = usePagePadding()
  const { currentSong, isPlaying } = usePlayer()
  const { position } = usePlayerProgress()
  const actions = useAudiobookActions()
  const { data, isLoading, error, refetch } = useQuery({ ...audiobookQuery(audiobookId), enabled: Number.isInteger(audiobookId) })
  const compact = !isDesktop

  const playingThis = data !== undefined && actions.isPlayingBook(data)
  const currentChapter = data !== undefined && playingThis ? currentChapterIndex(data.chapters, currentSong?.id ?? null, position) : -1

  return (
    <ScrollView style={styles.screen} contentContainerStyle={[styles.page, compact && styles.pageCompact, padding]}>
      <BackButton />
      {isLoading && <StateView kind="loading" />}
      {error !== null && (
        <StateView
          kind="error"
          title={error instanceof ApiError && error.status === 404 ? 'Audiobook not found' : undefined}
          message={error.message}
          onRetry={refetch}
        />
      )}
      {data !== undefined && (
        <>
          <CollectionHeader
            kicker="AUDIOBOOK"
            title={data.title}
            subtitle={data.author ?? undefined}
            meta={audiobookMeta(data)}
            coverArtId={data.coverArtId}
            fallbackIcon="book"
            compact={compact}
          >
            <Button
              label={playingThis ? (isPlaying ? 'Pause' : 'Resume') : audiobookPlayLabel(data)}
              variant="primary"
              icon={playingThis && isPlaying ? 'pause' : 'play'}
              disabled={data.parts.length === 0}
              onPress={() => actions.playBook(data)}
            />
            <Button
              label={data.isFinished ? 'Finished' : 'Mark finished'}
              icon="check"
              loading={actions.isSettingFinished}
              onPress={() => actions.toggleFinished(data)}
            />
          </CollectionHeader>

          <AudiobookProgress label={audiobookProgressLabel(data)} fraction={audiobookProgressFraction(data)} />

          {data.description !== null && <Text style={bookStyles.description} numberOfLines={compact ? 5 : 4}>{data.description}</Text>}

          <View style={compact ? styles.sectionCompact : styles.section}>
            <SectionHeader number="01" title="Chapters" />
            <ChapterList chapters={data.chapters} currentIndex={currentChapter} onPlay={(chapter) => actions.playChapter(data, chapter)} />
          </View>
        </>
      )}
    </ScrollView>
  )
}
