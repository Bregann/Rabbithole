import SectionHeader from '@/components/common/SectionHeader'
import StateView from '@/components/common/StateView'
import BackButton from '@/components/library/BackButton'
import MediaCollection from '@/components/media/MediaCollection'
import OnAirBar from '@/components/stations/OnAirBar'
import StationHero from '@/components/stations/StationHero'
import StationTile from '@/components/stations/StationTile'
import { usePlayer } from '@/context/playerContext'
import { genresQuery, playlistsQuery, yearsQuery } from '@/helpers/api/queryHelper'
import { pluralise } from '@/helpers/ui/formatHelper'
import { decadeStationName, hasDecadeStation, isSameStation, libraryStation, stationOf } from '@/helpers/ui/stationHelper'
import { useTuneIn } from '@/hooks/player/useTuneIn'
import { usePagePadding } from '@/hooks/ui/usePagePadding'
import { useResponsive } from '@/hooks/ui/useResponsive'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { StationRef } from '@/interfaces/stations/StationRef'
import { makePageStyles } from '@/styles/pageStyles'
import { useQuery } from '@tanstack/react-query'
import { ScrollView, Text, View } from 'react-native'

/** Genres with the most songs get a station; a long tail of one-album genres would bury them */
const GENRE_STATIONS = 24

export default function StationsScreen() {
  const styles = useThemedStyles(makePageStyles)
  const { isDesktop } = useResponsive()
  const padding = usePagePadding()
  const { source, stop } = usePlayer()
  const { tuneIn, tuning } = useTuneIn()
  const years = useQuery(yearsQuery())
  const genres = useQuery(genresQuery())
  const playlists = useQuery(playlistsQuery())
  const section = isDesktop ? styles.section : styles.sectionCompact
  const onAir = stationOf(source)

  const decades = (years.data?.decades ?? []).filter((decade) => hasDecadeStation(decade.decade))
  const topGenres = [...(genres.data?.genres ?? [])].sort((a, b) => b.songCount - a.songCount).slice(0, GENRE_STATIONS)
  const playlistStations = (playlists.data?.playlists ?? []).filter((playlist) => playlist.songCount > 0)

  const tileProps = (station: StationRef) => ({
    onAir: isSameStation(station, onAir),
    tuning: isSameStation(station, tuning),
    onPress: () => tuneIn(station),
  })

  // Sections are numbered in the order they appear, skipping any that are empty
  const sections = [
    decades.length > 0 ? 'decades' : null,
    topGenres.length > 0 ? 'genres' : null,
    playlistStations.length > 0 ? 'playlists' : null,
  ].filter((name) => name !== null)
  const numberOf = (name: string) => String(sections.indexOf(name) + 1).padStart(2, '0')
  const isLoading = years.isLoading || genres.isLoading || playlists.isLoading

  return (
    <ScrollView style={styles.screen} contentContainerStyle={[styles.page, !isDesktop && styles.pageCompact, padding]}>
      {!isDesktop && <BackButton />}
      <Text style={[styles.title, !isDesktop && styles.titleCompact]} accessibilityRole="header">Radio</Text>

      {onAir !== null && source !== null && <OnAirBar stationName={source.name} onStop={stop} />}

      <StationHero
        onAir={isSameStation(libraryStation, onAir)}
        tuning={isSameStation(libraryStation, tuning)}
        compact={!isDesktop}
        onTuneIn={() => tuneIn(libraryStation)}
      />

      {isLoading && <StateView kind="loading" />}

      {decades.length > 0 && (
        <View style={section}>
          <SectionHeader number={numberOf('decades')} title="Decades" />
          <MediaCollection>
            {decades.map((decade) => (
              <StationTile
                key={decade.decade}
                name={decadeStationName(decade.decade)}
                detail={pluralise(decade.albumCount, 'ALBUM')}
                coverArtId={decade.coverArtIds[0] ?? null}
                {...tileProps({ kind: 'Decade', id: String(decade.decade) })}
              />
            ))}
          </MediaCollection>
        </View>
      )}

      {topGenres.length > 0 && (
        <View style={section}>
          <SectionHeader number={numberOf('genres')} title="Genres" />
          <MediaCollection>
            {topGenres.map((genre) => (
              <StationTile
                key={genre.name}
                name={`${genre.name} Radio`}
                detail={pluralise(genre.songCount, 'SONG')}
                {...tileProps({ kind: 'Genre', id: genre.name })}
              />
            ))}
          </MediaCollection>
        </View>
      )}

      {playlistStations.length > 0 && (
        <View style={section}>
          <SectionHeader number={numberOf('playlists')} title="Playlists" />
          <MediaCollection>
            {playlistStations.map((playlist) => (
              <StationTile
                key={playlist.id}
                name={playlist.name}
                detail={pluralise(playlist.songCount, 'SONG')}
                coverArtId={playlist.coverArtId}
                {...tileProps({ kind: 'Playlist', id: playlist.id })}
              />
            ))}
          </MediaCollection>
        </View>
      )}
    </ScrollView>
  )
}
