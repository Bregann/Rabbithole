import Button from '@/components/common/Button'
import StateView from '@/components/common/StateView'
import TrackList from '@/components/media/TrackList'
import BackButton from '@/components/library/BackButton'
import CollectionHeader from '@/components/library/CollectionHeader'
import { usePlayer } from '@/context/playerContext'
import { useSongActions } from '@/context/songActionsContext'
import { ApiError } from '@/helpers/api/apiError'
import { radioQuery } from '@/helpers/api/queryHelper'
import { collectionMeta } from '@/helpers/ui/libraryHelper'
import { isRadioSeedKind, radioSource, radioSubtitle } from '@/helpers/ui/radioHelper'
import { usePagePadding } from '@/hooks/ui/usePagePadding'
import { useResponsive } from '@/hooks/ui/useResponsive'
import { useSongLinks } from '@/hooks/ui/useSongLinks'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { useToggleFavourite } from '@/hooks/player/useToggleFavourite'
import { makePageStyles } from '@/styles/pageStyles'
import { useQuery } from '@tanstack/react-query'
import { useLocalSearchParams } from 'expo-router'
import { ScrollView } from 'react-native'

/**
 * A radio as a page: the songs "Start radio" would play, to look through before playing. It shares the radio's
 * query, so playing from here and "Start radio" straight after play the same songs.
 */
export default function RadioScreen() {
  const styles = useThemedStyles(makePageStyles)
  const { kind, id } = useLocalSearchParams<{ kind: string, id: string }>()
  const { isDesktop } = useResponsive()
  const padding = usePagePadding()
  const { play, currentSong } = usePlayer()
  const { openSongActions } = useSongActions()
  const toggleFavourite = useToggleFavourite()
  const { openArtist, openAlbum } = useSongLinks()
  const validKind = isRadioSeedKind(kind)
  const seed = { kind: validKind ? kind : 'song' as const, id }
  const { data, isLoading, error, refetch } = useQuery({ ...radioQuery(seed), enabled: validKind })

  const source = data ? radioSource(seed, data.name) : null
  const durationSeconds = data?.songs.reduce((total, song) => total + song.durationSeconds, 0) ?? 0

  return (
    <ScrollView style={styles.screen} contentContainerStyle={[styles.page, !isDesktop && styles.pageCompact, padding]}>
      <BackButton />
      {!validKind && <StateView kind="error" title="Radio not found" message="This link doesn't point to a radio." />}
      {isLoading && <StateView kind="loading" />}
      {error !== null && (
        <StateView
          kind="error"
          title={error instanceof ApiError && error.status === 404 ? 'No radio for this' : undefined}
          message={error.message}
          onRetry={refetch}
        />
      )}
      {data !== undefined && source !== null && (
        <>
          <CollectionHeader
            kicker="RADIO"
            title={data.name}
            subtitle={radioSubtitle(seed.kind)}
            meta={collectionMeta(data.songs.length, durationSeconds)}
            coverArtId={data.songs[0]?.coverArtId ?? null}
            fallbackIcon="radio"
            compact={!isDesktop}
          >
            <Button label="Play" variant="primary" icon="play" onPress={() => play(data.songs, 0, source)} />
            <Button label="Shuffle" icon="shuffle" onPress={() => play(data.songs, 0, source, { shuffle: true })} />
          </CollectionHeader>
          <TrackList
            songs={data.songs}
            currentSongId={currentSong?.id ?? null}
            showCover
            showAlbum
            onPlay={(index) => play(data.songs, index, source)}
            onToggleFavourite={toggleFavourite}
            onOpenArtist={openArtist}
            onOpenAlbum={openAlbum}
            onMore={(song, _index, anchor) => openSongActions({ song, anchor })}
          />
        </>
      )}
    </ScrollView>
  )
}
