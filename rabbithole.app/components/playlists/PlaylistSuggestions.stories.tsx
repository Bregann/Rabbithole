import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { albumSongs } from '../../.storybook/world/sampleData'
import { expect, fn } from 'storybook/test'
import PlaylistSuggestions from './PlaylistSuggestions'

const songs = albumSongs.slice(0, 5)

const meta = {
  component: PlaylistSuggestions,
  args: {
    songs,
    currentSongId: null,
    addingSongId: null,
    onPlay: fn(),
    onAdd: fn(),
    onToggleFavourite: fn(),
    onOpenArtist: fn(),
    onOpenAlbum: fn(),
    onMore: fn(),
  },
} satisfies Meta<typeof PlaylistSuggestions>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: `Add ${songs[1].title} to this playlist` }))
    await expect(args.onAdd).toHaveBeenCalledWith(songs[1])
  },
}

/** While one song is being added, none of the add buttons can be pressed */
export const Adding: Story = {
  args: { addingSongId: songs[0].id },
  play: async ({ canvas }) => {
    await expect(canvas.getByRole('button', { name: `Add ${songs[2].title} to this playlist` })).toHaveAttribute('aria-disabled', 'true')
  },
}

export const Playing: Story = { args: { currentSongId: songs[2].id } }

export const Phone: Story = { globals: { viewport: { value: 'phone' } } }
