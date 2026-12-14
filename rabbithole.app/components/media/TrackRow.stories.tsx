import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { SongItem } from '@/interfaces/api/shared/SongItem'
import { expect, fn } from 'storybook/test'
import TrackRow from './TrackRow'

const song: SongItem = {
  id: 'so-1',
  title: 'Harbour Lights',
  artistName: 'The Lowlands',
  artistId: 'ar-1',
  albumName: 'Paper Moons',
  albumId: 'al-1',
  podcastId: null,
  audiobookId: null,
  coverArtId: null,
  contentType: 'audio/flac',
  durationSeconds: 222,
  trackNumber: 1,
  isFavourite: false,
  playCount: 86,
  kind: 'Song',
}

const meta = {
  component: TrackRow,
  args: { song, number: 1, isCurrent: false, showCover: true, onPress: fn(), onToggleFavourite: fn(), onMore: fn() },
} satisfies Meta<typeof TrackRow>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {}

export const Playing: Story = { args: { isCurrent: true } }

export const Liked: Story = {
  args: { song: { ...song, isFavourite: true } },
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Unfavourite' }))
    await expect(args.onToggleFavourite).toHaveBeenCalledOnce()
  },
}

export const WithAlbumAndLinks: Story = { args: { showAlbum: true, onOpenArtist: fn(), onOpenAlbum: fn() } }

/** "On repeat" on Home */
export const OnRepeat: Story = { args: { bigNumber: true, trailingLabel: '86 plays' } }

/** "Songs that fit this playlist" */
export const Suggestion: Story = {
  args: { onAdd: fn(), addLabel: 'Add to playlist' },
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Add to playlist' }))
    await expect(args.onAdd).toHaveBeenCalledOnce()
    await expect(args.onPress).not.toHaveBeenCalled()
  },
}

export const LongNames: Story = {
  args: {
    showAlbum: true,
    song: { ...song, title: 'The Long Goodbye at the End of the Harbour Wall (Extended Mix)', artistName: 'The Lowlands, Ada Wren & Marlow Pike' },
  },
}
