import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { audiobookPart, episode, song } from '../../.storybook/world/sampleData'
import { expect, fn, screen, userEvent } from 'storybook/test'
import SongActionsModal from './SongActionsModal'

const meta = {
  component: SongActionsModal,
  args: {
    song: song(),
    anchor: null,
    canRemoveFromPlaylist: false,
    canRemoveFromQueue: false,
    onPlayNext: fn(),
    onAddToQueue: fn(),
    onAddToPlaylist: fn(),
    onStartRadio: fn(),
    onGoToRadio: fn(),
    onGoToAlbum: fn(),
    onGoToArtist: fn(),
    onGoToPodcast: fn(),
    onGoToAudiobook: fn(),
    onRemoveFromPlaylist: fn(),
    onRemoveFromQueue: fn(),
    onNotForMe: fn(),
    onClose: fn(),
  },
} satisfies Meta<typeof SongActionsModal>

export default meta
type Story = StoryObj<typeof meta>

export const Song: Story = {
  play: async ({ args }) => {
    await userEvent.click(await screen.findByRole('menuitem', { name: 'Start radio' }))
    await expect(args.onStartRadio).toHaveBeenCalledOnce()
    await expect(screen.queryByRole('menuitem', { name: 'Remove from queue' })).toBeNull()
  },
}

/** In a playlist you can edit */
export const InPlaylist: Story = {
  args: { canRemoveFromPlaylist: true },
  play: async ({ args }) => {
    await userEvent.click(await screen.findByRole('menuitem', { name: 'Remove from this playlist' }))
    await expect(args.onRemoveFromPlaylist).toHaveBeenCalledOnce()
  },
}

export const InQueue: Story = { args: { canRemoveFromQueue: true } }

/** An episode isn't in Navidrome: no playlists or radio, but its podcast */
export const Episode: Story = {
  args: { song: episode() },
  play: async () => {
    await expect(await screen.findByRole('menuitem', { name: 'Go to podcast' })).toBeVisible()
    await expect(screen.queryByRole('menuitem', { name: 'Add to playlist' })).toBeNull()
  },
}

export const AudiobookPart: Story = { args: { song: audiobookPart() } }

export const RightClick: Story = { args: { anchor: { x: 320, y: 140 } } }
