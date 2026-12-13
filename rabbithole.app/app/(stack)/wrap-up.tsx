import Button from '@/components/common/Button'
import SectionHeader from '@/components/common/SectionHeader'
import StateView from '@/components/common/StateView'
import TopArtistTile from '@/components/discover/TopArtistTile'
import BackButton from '@/components/library/BackButton'
import MediaCollection, { SHELF_TILE_WIDTH } from '@/components/media/MediaCollection'
import MediaTile from '@/components/media/MediaTile'
import WrapUpBarChart from '@/components/wrapUp/WrapUpBarChart'
import WrapUpHeader from '@/components/wrapUp/WrapUpHeader'
import WrapUpHeadline from '@/components/wrapUp/WrapUpHeadline'
import WrapUpMoment from '@/components/wrapUp/WrapUpMoment'
import WrapUpSongRow from '@/components/wrapUp/WrapUpSongRow'
import { usePlayer } from '@/context/playerContext'
import { QueryKeys } from '@/helpers/api/QueryKeys'
import { wrapUpQuery, wrapUpYearsQuery } from '@/helpers/api/queryHelper'
import { useMutationPost } from '@/helpers/mutations/useMutationPost'
import { pluralise } from '@/helpers/ui/formatHelper'
import { deviceTimeZone } from '@/helpers/ui/timeZoneHelper'
import {
  HOUR_LABELS, MONTH_LABELS, MONTH_NAMES, WEEKDAY_LABELS, WEEKDAY_NAMES,
  emptyWrapUpMessage, hourName, listeningPersona, listeningTime, localDateTime, longDate, rankedPlays, shortDate, wrapUpTitle,
} from '@/helpers/ui/wrapUpHelper'
import { usePagePadding } from '@/hooks/ui/usePagePadding'
import { useResponsive } from '@/hooks/ui/useResponsive'
import { useWrapUpImage } from '@/hooks/wrapUp/useWrapUpImage'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { SongItem } from '@/interfaces/api/shared/SongItem'
import { SaveWrapUpPlaylistDto } from '@/interfaces/api/wrapUp/SaveWrapUpPlaylistDto'
import { SaveWrapUpPlaylistRequest } from '@/interfaces/api/wrapUp/SaveWrapUpPlaylistRequest'
import { makePageStyles } from '@/styles/pageStyles'
import { makeWrapUpStyles } from '@/styles/wrapUpStyles'
import { useQuery } from '@tanstack/react-query'
import { useLocalSearchParams, useRouter } from 'expo-router'
import { ScrollView, Text, View } from 'react-native'

const HOUR_NAMES = Array.from({ length: 24 }, (_, hour) => `${hourName(hour)} to ${hourName((hour + 1) % 24)}`)

export default function WrapUpScreen() {
  const styles = useThemedStyles(makePageStyles)
  const wrapUpStyles = useThemedStyles(makeWrapUpStyles)
  const router = useRouter()
  const params = useLocalSearchParams<{ year?: string }>()
  const { isDesktop } = useResponsive()
  const padding = usePagePadding()
  const { play, currentSong } = usePlayer()
  const timeZone = deviceTimeZone()
  const years = useQuery(wrapUpYearsQuery(timeZone))

  // The year asked for, else the newest year with listens, else this year
  const year = Number(params.year) || years.data?.years[0]?.year || new Date().getFullYear()
  const { data, isLoading, error, refetch } = useQuery({ ...wrapUpQuery(year, timeZone), enabled: params.year !== undefined || years.data !== undefined })

  const save = useMutationPost<SaveWrapUpPlaylistRequest, SaveWrapUpPlaylistDto>({
    url: '/api/WrapUp/SaveTopSongsPlaylist',
    invalidateQueries: [[QueryKeys.Playlists], [QueryKeys.Home]],
    successMessage: 'Saved to your playlists',
    onSuccess: (saved) => saved && router.push({ pathname: '/playlist/[id]', params: { id: saved.playlistId } }),
  })

  const shareImage = useWrapUpImage(year, timeZone)

  const compact = !isDesktop
  const section = compact ? styles.sectionCompact : styles.section
  const tileWidth = compact ? SHELF_TILE_WIDTH : undefined
  const importing = years.data?.importingListenBrainz ?? false
  const librarySongs: SongItem[] = data?.topSongs.flatMap((item) => (item.song !== null ? [item.song] : [])) ?? []
  const source = { kind: 'queue' as const, id: null, name: `Your top songs ${year}` }
  const persona = data ? listeningPersona(data.hourMinutes) : null

  return (
    <ScrollView style={styles.screen} contentContainerStyle={[styles.page, compact && styles.pageCompact, padding]}>
      <BackButton />
      <WrapUpHeader
        title={data ? wrapUpTitle(data.year, data.isFinished) : String(year)}
        years={years.data?.years.map((item) => item.year) ?? []}
        selectedYear={year}
        importing={importing && (data?.listenCount ?? 0) > 0}
        compact={compact}
        onSelectYear={(selected) => router.setParams({ year: String(selected) })}
      />

      {(isLoading || years.isLoading) && <StateView kind="loading" />}
      {error !== null && <StateView kind="error" message={error.message} onRetry={refetch} />}
      {data !== undefined && data.listenCount === 0 && <StateView kind="empty" message={emptyWrapUpMessage(year, importing)} />}

      {data !== undefined && data.listenCount > 0 && (
        <>
          <WrapUpHeadline
            minutes={data.minutes}
            songCount={data.songCount}
            artistCount={data.artistCount}
            albumCount={data.albumCount}
            daysListened={data.daysListened}
            compact={compact}
          />
          <View style={wrapUpStyles.shareActions}>
            <Button label={shareImage.label} icon="download" loading={shareImage.saving} onPress={shareImage.save} />
          </View>

          <View style={section}>
            <SectionHeader number="01" title="Your top artists" />
            <MediaCollection shelfOnPhone>
              {data.topArtists.map((item, index) => (
                <TopArtistTile
                  key={item.name}
                  name={item.name}
                  meta={rankedPlays(index + 1, item.listenCount)}
                  coverArtId={item.artist?.coverArtId ?? null}
                  inLibrary={item.artist !== null}
                  width={tileWidth}
                  onPress={() => item.artist && router.push({ pathname: '/artist/[id]', params: { id: item.artist.id } })}
                />
              ))}
            </MediaCollection>
          </View>

          <View style={section}>
            <SectionHeader number="02" title="Your top songs" />
            <View style={wrapUpStyles.songActions}>
              <Button label="Play" variant="primary" icon="play" disabled={librarySongs.length === 0} onPress={() => play(librarySongs, 0, source)} />
              <Button
                label="Save your top 100"
                icon="plus"
                loading={save.isPending}
                onPress={() => save.mutate({ year, timeZone })}
              />
            </View>
            <View>
              {data.topSongs.map((item, index) => (
                <WrapUpSongRow
                  key={`${item.artistName}-${item.title}`}
                  rank={index + 1}
                  title={item.title}
                  artistName={item.artistName}
                  meta={pluralise(item.listenCount, 'PLAY')}
                  coverArtId={item.song?.coverArtId ?? null}
                  inLibrary={item.song !== null}
                  isPlaying={item.song !== null && item.song.id === currentSong?.id}
                  onPress={() => item.song && play(librarySongs, librarySongs.indexOf(item.song), source)}
                />
              ))}
            </View>
          </View>

          {data.topAlbums.length > 0 && (
            <View style={section}>
              <SectionHeader number="03" title="Your top albums" />
              <MediaCollection shelfOnPhone>
                {data.topAlbums.map((item, index) => (
                  <MediaTile
                    key={`${item.artistName}-${item.name}`}
                    title={item.name}
                    subtitle={item.artistName}
                    meta={compact ? null : item.album === null ? 'NOT IN YOUR LIBRARY' : pluralise(item.listenCount, 'PLAY')}
                    coverArtId={item.album?.coverArtId ?? null}
                    badge={`#${index + 1}`}
                    fallbackIcon="disc"
                    width={tileWidth}
                    onPress={() => item.album && router.push({ pathname: '/album/[id]', params: { id: item.album.id } })}
                  />
                ))}
              </MediaCollection>
            </View>
          )}

          <View style={section}>
            <SectionHeader number={data.topAlbums.length > 0 ? '04' : '03'} title="When you listened" />
            <View style={wrapUpStyles.charts}>
              {persona !== null && (
                <View style={wrapUpStyles.persona}>
                  <Text style={wrapUpStyles.personaTitle}>{persona.title}</Text>
                  <Text style={wrapUpStyles.personaDetail}>{persona.detail}</Text>
                </View>
              )}
              <WrapUpBarChart title="Month by month" values={data.months.map((month) => month.minutes)} labels={MONTH_LABELS} names={MONTH_NAMES} height={compact ? 110 : 140} />
              <View style={wrapUpStyles.chartRow}>
                <View style={wrapUpStyles.chartRowItem}>
                  <WrapUpBarChart title="Through the day" values={data.hourMinutes} labels={HOUR_LABELS} names={HOUR_NAMES} height={compact ? 90 : 110} />
                </View>
                <View style={wrapUpStyles.chartRowItem}>
                  <WrapUpBarChart title="Through the week" values={data.weekdayMinutes} labels={WEEKDAY_LABELS} names={WEEKDAY_NAMES} height={compact ? 90 : 110} />
                </View>
              </View>
            </View>
          </View>

          <View style={section}>
            <SectionHeader number={data.topAlbums.length > 0 ? '05' : '04'} title="Moments" />
            <View style={wrapUpStyles.moments}>
              {data.busiestDay !== null && (
                <WrapUpMoment
                  label="BIGGEST DAY"
                  value={longDate(data.busiestDay.date)}
                  detail={`${listeningTime(data.busiestDay.minutes)} across ${data.busiestDay.listenCount} songs`}
                />
              )}
              {data.longestStreak !== null && (
                <WrapUpMoment
                  label="LONGEST STREAK"
                  value={`${data.longestStreak.days} day${data.longestStreak.days === 1 ? '' : 's'} in a row`}
                  detail={`${shortDate(data.longestStreak.startDate)} to ${shortDate(data.longestStreak.endDate)}`}
                />
              )}
              {data.firstListen !== null && (
                <WrapUpMoment
                  label="FIRST SONG OF THE YEAR"
                  value={data.firstListen.title}
                  detail={`${data.firstListen.artistName}, ${localDateTime(data.firstListen.listenedAt)}`}
                />
              )}
            </View>
          </View>
        </>
      )}
    </ScrollView>
  )
}
