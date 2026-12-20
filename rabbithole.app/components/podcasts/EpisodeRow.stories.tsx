import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { podcastEpisode } from '../../.storybook/world/sampleData'
import { expect, fn } from 'storybook/test'
import EpisodeRow from './EpisodeRow'

const meta = {
  component: EpisodeRow,
  args: { episode: podcastEpisode(), showPodcast: false, isCurrent: false, onPlay: fn(), onTogglePlayed: fn(), onMore: fn() },
} satisfies Meta<typeof EpisodeRow>

export default meta
type Story = StoryObj<typeof meta>

export const NotStarted: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Mark as played' }))
    await expect(args.onTogglePlayed).toHaveBeenCalledOnce()
    await expect(args.onPlay).not.toHaveBeenCalled()
    await userEvent.click(canvas.getByText('The bakery at 3am'))
    await expect(args.onPlay).toHaveBeenCalledOnce()
  },
}

export const HalfWay: Story = { args: { episode: podcastEpisode({ positionSeconds: 1_260 }) } }

/** Played episodes fade back; the button unmarks them */
export const Played: Story = {
  args: { episode: podcastEpisode({ isPlayed: true }) },
  play: async ({ canvas }) => {
    await expect(canvas.getByRole('button', { name: 'Mark as not played' })).toBeVisible()
  },
}

export const Playing: Story = { args: { isCurrent: true, episode: podcastEpisode({ positionSeconds: 300 }) } }

/** In lists across podcasts: the podcast's name and artwork */
export const WithPodcast: Story = { args: { showPodcast: true } }

export const NoSummary: Story = { args: { episode: podcastEpisode({ summary: null, seasonNumber: null, episodeNumber: null }) } }

export const LongTitle: Story = {
  args: { episode: podcastEpisode({ title: 'The bakery at 3am, the night bus driver, and the lighthouse keeper who never sleeps: a long conversation' }) },
}

export const Phone: Story = { globals: { viewport: { value: 'phone' } }, args: { showPodcast: true } }

export const MoreOptions: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'More options' }))
    await expect(args.onMore).toHaveBeenCalledWith(null)
  },
}

/** Where downloads can be kept, each episode has its own download button */
export const Downloadable: Story = {
  args: { onDownload: fn() },
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Download episode' }))
    await expect(args.onDownload).toHaveBeenCalledOnce()
    await expect(args.onPlay).not.toHaveBeenCalled()
  },
}

export const Downloaded: Story = {
  args: { onDownload: fn() },
  parameters: { world: { download: { state: 'downloaded', downloadedSongs: 1, totalSongs: 1, bytes: 30_000_000 } } },
  play: async ({ canvas }) => {
    await expect(canvas.getByRole('button', { name: 'Downloaded. Remove download' })).toBeVisible()
  },
}

/** No button where downloads can't be kept */
export const NotDownloadable: Story = {
  play: async ({ canvas }) => {
    await expect(canvas.queryByRole('button', { name: 'Download episode' })).toBeNull()
  },
}
