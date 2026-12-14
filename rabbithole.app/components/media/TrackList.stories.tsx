import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { albumSongs, playlistDetail } from '../../.storybook/world/sampleData'
import { expect, fn } from 'storybook/test'
import TrackList from './TrackList'

const meta = {
  component: TrackList,
  args: {
    songs: albumSongs,
    currentSongId: null,
    numbering: 'track',
    onPlay: fn(),
    onToggleFavourite: fn(),
    onOpenArtist: fn(),
    onMore: fn(),
  },
} satisfies Meta<typeof TrackList>

export default meta
type Story = StoryObj<typeof meta>

/** An album page: track numbers, no covers, no album column */
export const Album: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByText('Low Tide'))
    await expect(args.onPlay).toHaveBeenCalledWith(6)
  },
}

/** A playlist: covers, albums and positions */
export const Playlist: Story = {
  args: { songs: playlistDetail().songs, numbering: 'position', showCover: true, showAlbum: true, onOpenAlbum: fn() },
}

export const Playing: Story = { args: { currentSongId: 'so-3' } }

export const Unnumbered: Story = { args: { numbering: 'none', showCover: true } }

export const Phone: Story = { args: { showCover: true }, globals: { viewport: { value: 'phone' } } }
