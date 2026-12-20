import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { podcastEpisode } from '../../.storybook/world/sampleData'
import { expect, fn } from 'storybook/test'
import EpisodeList from './EpisodeList'

const episodes = [
  podcastEpisode(),
  podcastEpisode({ id: '11', title: 'Night buses', episodeNumber: 3, positionSeconds: 900 }),
  podcastEpisode({ id: '10', title: 'The lighthouse keeper', episodeNumber: 2, isPlayed: true }),
  podcastEpisode({ id: '9', title: 'Hospital porters', episodeNumber: 1, isPlayed: true }),
]

const meta = {
  component: EpisodeList,
  args: { episodes, showPodcast: false, currentId: null, onPlay: fn(), onTogglePlayed: fn(), onMore: fn() },
} satisfies Meta<typeof EpisodeList>

export default meta
type Story = StoryObj<typeof meta>

/** Each row hands its own episode back */
export const Default: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByText('Night buses'))
    await expect(args.onPlay).toHaveBeenCalledWith(episodes[1])
    await userEvent.click(canvas.getAllByRole('button', { name: 'Mark as not played' })[0])
    await expect(args.onTogglePlayed).toHaveBeenCalledWith(episodes[2])
  },
}

export const Playing: Story = { args: { currentId: '11' } }

export const AcrossPodcasts: Story = { args: { showPodcast: true } }

export const Empty: Story = { args: { episodes: [] } }

/** With downloads, each row's download button hands its own episode back */
export const WithDownloads: Story = {
  args: { onDownload: fn() },
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getAllByRole('button', { name: 'Download episode' })[1])
    await expect(args.onDownload).toHaveBeenCalledWith(episodes[1])
  },
}
