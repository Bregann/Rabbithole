import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { albumDetail, albumSongs, audiobookDetail, playlistDetail, podcastEpisode } from '../../.storybook/world/sampleData'
import { expect, fn } from 'storybook/test'
import DownloadRow from './DownloadRow'

const meta = {
  component: DownloadRow,
  args: {
    collection: { kind: 'album', id: 'al-1', addedAt: 0, album: albumDetail() },
    onPress: fn(),
    onMore: fn(),
    onRemove: fn(),
  },
  parameters: { world: { download: { state: 'downloaded', downloadedSongs: 8, totalSongs: 8, bytes: 246_000_000 } } },
} satisfies Meta<typeof DownloadRow>

export default meta
type Story = StoryObj<typeof meta>

export const Album: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('link', { name: /Paper Moons/ }))
    await expect(args.onPress).toHaveBeenCalledOnce()
    await userEvent.click(canvas.getByRole('button', { name: 'Remove download of Paper Moons' }))
    await expect(args.onRemove).toHaveBeenCalledOnce()
  },
}

export const Playlist: Story = {
  args: { collection: { kind: 'playlist', id: 'pl-1', addedAt: 0, playlist: playlistDetail() } },
  parameters: { world: { download: { state: 'downloading', downloadedSongs: 5, totalSongs: 8, bytes: 150_000_000 } } },
}

/** The liked songs have no cover and no menu */
export const LikedSongs: Story = {
  args: { collection: { kind: 'liked', id: 'liked', addedAt: 0, liked: { songs: albumSongs } }, onMore: undefined },
  parameters: { world: { download: { state: 'incomplete', downloadedSongs: 6, totalSongs: 8, bytes: 180_000_000 } } },
}

/** An audiobook counts its files; it opens its own page, with no menu here */
export const Audiobook: Story = {
  args: { collection: { kind: 'audiobook', id: '1', addedAt: 0, audiobook: audiobookDetail() }, onMore: undefined },
  parameters: { world: { download: { state: 'downloaded', downloadedSongs: 3, totalSongs: 3, bytes: 66_000_000 } } },
  play: async ({ canvas }) => {
    await expect(canvas.getByText('3 FILES · 66 MB')).toBeVisible()
  },
}

export const Episode: Story = {
  args: { collection: { kind: 'episode', id: 'episode-12', addedAt: 0, episode: podcastEpisode() }, onMore: undefined },
  parameters: { world: { download: { state: 'downloaded', downloadedSongs: 1, totalSongs: 1, bytes: 30_000_000 } } },
  play: async ({ canvas }) => {
    await expect(canvas.getByText('1 EPISODE · 30 MB')).toBeVisible()
  },
}
