import { downloadManager } from '@/downloads/downloadManager'
import { episodeDownload } from '@/downloads/downloadedCollections'
import { notificationHelper } from '@/helpers/ui/notificationHelper'
import { DownloadConfirm } from '@/hooks/downloads/useCollectionDownload'
import { PodcastEpisodeItem } from '@/interfaces/api/shared/PodcastEpisodeItem'
import { useState } from 'react'

interface EpisodeDownload {
  /** False where nothing can be kept (a web page that isn't https): hide the buttons */
  isSupported: boolean
  /** An episode's download button: download it, try it again, or ask to remove it */
  press: (_episode: PodcastEpisodeItem) => void
  confirm: DownloadConfirm
}

/** The download buttons on a list of episodes, and the page's "Remove download?" */
export function useEpisodeDownload(): EpisodeDownload {
  const [removing, setRemoving] = useState<PodcastEpisodeItem | null>(null)
  const close = () => setRemoving(null)

  const press = (episode: PodcastEpisodeItem) => {
    const status = downloadManager.getStatus('episode', episode.id)

    if (status.state === 'incomplete') {
      void downloadManager.retry()
      return
    }

    if (status.state !== 'none') {
      setRemoving(episode)
      return
    }

    void downloadManager.download(episodeDownload(episode, Date.now()))
    notificationHelper.success(`Downloading ${episode.title}`)
  }

  const isDownloading = removing !== null && downloadManager.getStatus('episode', removing.id).state === 'downloading'

  return {
    isSupported: downloadManager.isSupported(),
    press,
    confirm: {
      visible: removing !== null,
      title: isDownloading ? 'Stop downloading?' : 'Remove download?',
      message: `${removing?.title ?? 'This episode'} stays in the podcast; it just won't play without a connection.`,
      confirmLabel: 'Remove',
      onConfirm: () => {
        if (removing !== null) {
          void downloadManager.remove('episode', removing.id)
        }

        close()
      },
      onClose: close,
    },
  }
}
