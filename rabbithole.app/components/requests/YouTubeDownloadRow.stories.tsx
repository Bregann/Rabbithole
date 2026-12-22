import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { YouTubeDownloadItem } from '@/interfaces/api/requests/GetYouTubeDownloadsDto'
import YouTubeDownloadRow from './YouTubeDownloadRow'

const video: YouTubeDownloadItem = {
  id: 1,
  url: 'https://www.youtube.com/watch?v=harbour-session',
  title: 'Harbour Lights (Acoustic Session)',
  channel: 'The Lowlands',
  thumbnailUrl: null,
  itemCount: 1,
  status: 'Done',
  progress: null,
  message: null,
  requestedAt: '2026-12-13T20:00:00Z',
  finishedAt: '2026-12-13T20:01:00Z',
}

const meta = { component: YouTubeDownloadRow } satisfies Meta<typeof YouTubeDownloadRow>

export default meta
type Story = StoryObj<typeof meta>

/** Just queued: the job hasn't read the link yet, so the title is the link itself */
export const Waiting: Story = {
  args: { download: { ...video, status: 'Queued', title: video.url, channel: null, itemCount: 0, finishedAt: null } },
}

export const Downloading: Story = { args: { download: { ...video, status: 'Downloading', progress: 0.42, finishedAt: null } } }

/** Saved, and Navidrome is scanning for it */
export const AddingToLibrary: Story = { args: { download: { ...video, status: 'Downloading', progress: 1 } } }

export const Saved: Story = { args: { download: video } }

export const SavedPlaylist: Story = {
  args: { download: { ...video, title: 'Late Night Sessions', channel: 'Kestrel & Vine', itemCount: 12, message: 'Saved 11 of 12' } },
}

export const Failed: Story = {
  args: {
    download: {
      ...video,
      status: 'Failed',
      message: 'Rabbithole can\'t save into the YouTube folder (/youtube). Let the container\'s user (uid 1654) write to it',
    },
  },
}

export const LongTitle: Story = {
  args: { download: { ...video, title: 'Harbour Lights (Live at the Lighthouse, Extended Sunrise Version with the Full Brass Section)' } },
}
