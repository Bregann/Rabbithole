import Button from '@/components/common/Button'
import SectionHeader from '@/components/common/SectionHeader'
import StateView from '@/components/common/StateView'
import MadeForYouCover from '@/components/discover/MadeForYouCover'
import MissingSongRow from '@/components/discover/MissingSongRow'
import RequestModal from '@/components/requests/RequestModal'
import BackButton from '@/components/library/BackButton'
import TrackList from '@/components/media/TrackList'
import { usePlayer } from '@/context/playerContext'
import { useSongActions } from '@/context/songActionsContext'
import { QueryKeys } from '@/helpers/api/QueryKeys'
import { ApiError } from '@/helpers/api/apiError'
import { discoverFeaturesQuery, madeForYouPlaylistQuery } from '@/helpers/api/queryHelper'
import { useMutationPost } from '@/helpers/mutations/useMutationPost'
import { libraryCoverageLabel, madeForYouCoverLabel, madeForYouCoverVariant, madeForYouSubtitle, savedPlaylistName } from '@/helpers/ui/discoverHelper'
import { requestQueryFor } from '@/helpers/ui/requestHelper'
import { useToggleFavourite } from '@/hooks/player/useToggleFavourite'
import { useRequestModal } from '@/hooks/requests/useRequestModal'
import { usePagePadding } from '@/hooks/ui/usePagePadding'
import { useResponsive } from '@/hooks/ui/useResponsive'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { CreatePlaylistDto } from '@/interfaces/api/playlists/CreatePlaylistDto'
import { CreatePlaylistRequest } from '@/interfaces/api/playlists/CreatePlaylistRequest'
import { SongItem } from '@/interfaces/api/shared/SongItem'
import { makeDiscoverStyles } from '@/styles/discoverStyles'
import { makeLibraryStyles } from '@/styles/libraryStyles'
import { makePageStyles } from '@/styles/pageStyles'
import { useQuery } from '@tanstack/react-query'
import { useLocalSearchParams, useRouter } from 'expo-router'
import { ScrollView, Text, View } from 'react-native'

export default function MadeForYouScreen() {
  const styles = useThemedStyles(makePageStyles)
  const discoverStyles = useThemedStyles(makeDiscoverStyles)
  const libraryStyles = useThemedStyles(makeLibraryStyles)
  const router = useRouter()
  const { id } = useLocalSearchParams<{ id: string }>()
  const { isDesktop } = useResponsive()
  const padding = usePagePadding()
  const { play, currentSong } = usePlayer()
  const { openSongActions } = useSongActions()
  const toggleFavourite = useToggleFavourite()
  const { data, isLoading, error, refetch } = useQuery(madeForYouPlaylistQuery(id))
  const { data: features } = useQuery(discoverFeaturesQuery())
  const requestModal = useRequestModal()

  const save = useMutationPost<CreatePlaylistRequest, CreatePlaylistDto>({
    url: '/api/Playlists/CreatePlaylist',
    invalidateQueries: [[QueryKeys.Playlists], [QueryKeys.Home]],
    successMessage: 'Saved to your playlists',
    onSuccess: (created) => created && router.push({ pathname: '/playlist/[id]', params: { id: created.id } }),
  })

  const librarySongs: SongItem[] = data?.songs.flatMap((song) => (song.librarySong !== null ? [song.librarySong] : [])) ?? []
  const missingSongs = data?.songs.filter((song) => song.librarySong === null) ?? []
  const source = data ? { kind: 'queue' as const, id: null, name: data.name } : null
  const compact = !isDesktop
  const coverSize = compact ? 220 : 232

  return (
    <ScrollView style={styles.screen} contentContainerStyle={[styles.page, compact && styles.pageCompact, padding]}>
      <BackButton />
      {isLoading && <StateView kind="loading" />}
      {error !== null && (
        <StateView
          kind="error"
          title={error instanceof ApiError && error.status === 404 ? 'Playlist not found' : undefined}
          message={error.message}
          onRetry={refetch}
        />
      )}
      {data !== undefined && source !== null && (
        <>
          <View style={[libraryStyles.collectionHeader, compact && libraryStyles.collectionHeaderCompact]}>
            <MadeForYouCover label={madeForYouCoverLabel(data.kind)} variant={madeForYouCoverVariant(data.kind)} size={coverSize} />
            <View style={[libraryStyles.collectionText, compact && libraryStyles.collectionTextCompact]}>
              <Text style={libraryStyles.kicker}>{`MADE FOR YOU · ${madeForYouSubtitle(data.kind, data.createdAt).toUpperCase()}`}</Text>
              <Text style={[libraryStyles.collectionTitle, compact && libraryStyles.collectionTitleCompact]} accessibilityRole="header">{data.name}</Text>
              {data.description !== null && (
                <Text style={[discoverStyles.madeForYouDescription, compact && discoverStyles.madeForYouDescriptionCompact]} numberOfLines={3}>{data.description}</Text>
              )}
              <Text style={libraryStyles.collectionMeta}>{libraryCoverageLabel(librarySongs.length, data.songs.length)}</Text>
              <View style={[libraryStyles.collectionActions, compact && libraryStyles.collectionActionsCompact]}>
                <Button label="Play" variant="primary" icon="play" onPress={() => play(librarySongs, 0, source)} disabled={librarySongs.length === 0} />
                <Button label="Shuffle" icon="shuffle" onPress={() => play(librarySongs, 0, source, { shuffle: true })} disabled={librarySongs.length === 0} />
                <Button
                  label="Save as playlist"
                  icon="plus"
                  loading={save.isPending}
                  disabled={librarySongs.length === 0}
                  onPress={() => save.mutate({ name: savedPlaylistName(data.name, data.createdAt), songIds: librarySongs.map((song) => song.id) })}
                />
              </View>
            </View>
          </View>

          {librarySongs.length > 0 && (
            <View style={compact ? styles.sectionCompact : styles.section}>
              <SectionHeader number="01" title="In your library" />
              <TrackList
                songs={librarySongs}
                currentSongId={currentSong?.id ?? null}
                showCover
                showAlbum
                onPlay={(index) => play(librarySongs, index, source)}
                onToggleFavourite={toggleFavourite}
                onMore={(song, _index, anchor) => openSongActions({ song, anchor })}
              />
            </View>
          )}

          {missingSongs.length > 0 && (
            <View style={compact ? styles.sectionCompact : styles.section}>
              <SectionHeader number={librarySongs.length > 0 ? '02' : '01'} title="Not in your library" />
              <View>
                {missingSongs.map((song, index) => (
                  <MissingSongRow
                    key={`${song.artistName}-${song.title}-${index}`}
                    title={song.title}
                    artistName={song.artistName}
                    albumName={song.albumName}
                    durationSeconds={song.durationSeconds}
                    coverUrl={song.coverUrl}
                    onRequest={features?.requestsEnabled === true ? () => requestModal.openRequest(requestQueryFor(song.artistName, song.albumName)) : undefined}
                  />
                ))}
              </View>
            </View>
          )}
        </>
      )}
      <RequestModal {...requestModal.modalProps} />
    </ScrollView>
  )
}
