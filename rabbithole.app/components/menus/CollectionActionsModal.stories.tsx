import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn, screen, userEvent } from 'storybook/test'
import CollectionActionsModal from './CollectionActionsModal'

const meta = {
  component: CollectionActionsModal,
  args: {
    collection: { kind: 'album', id: 'al-1', name: 'Paper Moons', subtitle: 'The Lowlands', coverArtId: 'al-1', artistId: 'ar-1' },
    onPlay: fn(),
    onShuffle: fn(),
    onPlayNext: fn(),
    onAddToQueue: fn(),
    onAddToPlaylist: fn(),
    onStartRadio: fn(),
    onGoToRadio: fn(),
    onTuneIn: fn(),
    onGoToArtist: fn(),
    download: { isDownloaded: false, onPress: fn() },
    onNotForMe: fn(),
    onClose: fn(),
  },
} satisfies Meta<typeof CollectionActionsModal>

export default meta
type Story = StoryObj<typeof meta>

export const Album: Story = {
  play: async ({ args }) => {
    await userEvent.click(await screen.findByRole('menuitem', { name: 'Go to artist' }))
    await expect(args.onGoToArtist).toHaveBeenCalledOnce()
    await expect(screen.queryByRole('menuitem', { name: 'Not for me' })).toBeNull()
    await expect(screen.queryByRole('menuitem', { name: 'Tune in' })).toBeNull()
  },
}

export const Downloaded: Story = { args: { download: { isDownloaded: true, onPress: fn() } } }

/** A playlist is already a mix: no radio, but it can be tuned in to as a station */
export const Playlist: Story = {
  args: { collection: { kind: 'playlist', id: 'pl-1', name: 'Late Night Drives', subtitle: 'Playlist · ben', coverArtId: 'pl-1' } },
  play: async ({ args }) => {
    await expect(await screen.findByRole('menuitem', { name: 'Shuffle' })).toBeVisible()
    await expect(screen.queryByRole('menuitem', { name: 'Start radio' })).toBeNull()
    await userEvent.click(screen.getByRole('menuitem', { name: 'Tune in' }))
    await expect(args.onTuneIn).toHaveBeenCalledOnce()
  },
}

/** An artist plays its popular songs and can be marked Not for me; no downloads */
export const Artist: Story = {
  args: { collection: { kind: 'artist', id: 'ar-1', name: 'The Lowlands', subtitle: 'Artist', coverArtId: 'ar-1' }, download: null },
  play: async ({ args }) => {
    await userEvent.click(await screen.findByRole('menuitem', { name: 'Play popular songs' }))
    await expect(args.onPlay).toHaveBeenCalledOnce()
  },
}

export const RightClick: Story = {
  args: { collection: { kind: 'album', id: 'al-1', name: 'Paper Moons', subtitle: 'The Lowlands', coverArtId: 'al-1', artistId: 'ar-1', anchor: { x: 300, y: 200 } } },
}
