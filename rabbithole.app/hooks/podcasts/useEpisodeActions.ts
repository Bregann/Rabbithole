import { usePlayer } from '@/context/playerContext'
import { useSongActions } from '@/context/songActionsContext'
import { QueryKeys } from '@/helpers/api/QueryKeys'
import { useMutationPost } from '@/helpers/mutations/useMutationPost'
import { episodeQueue, episodeToSong, resumeSeconds } from '@/helpers/ui/podcastHelper'
import { MenuAnchor } from '@/interfaces/MenuAnchor'
import { SetEpisodePlayedRequest } from '@/interfaces/api/podcasts/SetEpisodePlayedRequest'
import { PodcastEpisodeItem } from '@/interfaces/api/shared/PodcastEpisodeItem'

/** Playing, marking and the "..." menu for an episode, shared by the podcast pages */
export function useEpisodeActions() {
  const { play, togglePlay, currentSong } = usePlayer()
  const { openSongActions } = useSongActions()

  const setPlayed = useMutationPost<SetEpisodePlayedRequest, void>({
    url: '/api/Podcasts/SetEpisodePlayed',
    invalidateQueries: [[QueryKeys.Podcasts], [QueryKeys.Podcast]],
  })

  return {
    currentId: currentSong?.id ?? null,
    /**
     * Plays the episode from where the listener left it; the one already playing just pauses or resumes. Given the list
     * it was picked from, the unplayed episodes below it are queued after it
     */
    playEpisode: (episode: PodcastEpisodeItem, list?: PodcastEpisodeItem[]) => {
      if (currentSong?.id === episode.id) {
        togglePlay()
        return
      }

      const queue = list !== undefined ? episodeQueue(episode, list) : [episode]
      play(queue.map(episodeToSong), 0, { kind: 'podcast', id: String(episode.podcastId), name: episode.podcastTitle }, { startSeconds: resumeSeconds(episode) })
    },
    togglePlayed: (episode: PodcastEpisodeItem) => setPlayed.mutate({ episodeId: episode.id, isPlayed: !episode.isPlayed }),
    openMore: (episode: PodcastEpisodeItem, anchor: MenuAnchor | null) => openSongActions({ song: episodeToSong(episode), anchor }),
  }
}
