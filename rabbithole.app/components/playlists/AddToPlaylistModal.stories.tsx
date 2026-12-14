import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { playlists } from '../../.storybook/world/sampleData'
import { expect, fn, screen, userEvent } from 'storybook/test'
import AddToPlaylistModal from './AddToPlaylistModal'

const meta = {
  component: AddToPlaylistModal,
  args: { songCount: 1, playlists, busy: false, onPick: fn(), onCreate: fn(), onClose: fn() },
} satisfies Meta<typeof AddToPlaylistModal>

export default meta
type Story = StoryObj<typeof meta>

// The sheet is a modal, drawn outside the story's root, so these look through the whole page

export const OneSong: Story = {
  play: async ({ args }) => {
    await userEvent.click(await screen.findByRole('button', { name: new RegExp(playlists[0].name) }))
    await expect(args.onPick).toHaveBeenCalledWith(playlists[0].id)
  },
}

export const SeveralSongs: Story = {
  args: { songCount: 12 },
  play: async () => {
    await expect(await screen.findByRole('dialog', { name: 'Add 12 songs to a playlist' })).toBeVisible()
  },
}

/** Create stays off until there's a name, then makes the playlist with it trimmed */
export const NewPlaylist: Story = {
  play: async ({ args }) => {
    const create = await screen.findByRole('button', { name: 'Create' })
    await expect(create).toHaveAttribute('aria-disabled', 'true')
    await userEvent.type(screen.getByLabelText('Or start a new one'), '  Late nights ')
    await userEvent.click(create)
    await expect(args.onCreate).toHaveBeenCalledWith('Late nights')
  },
}

export const Loading: Story = {
  args: { playlists: undefined },
  play: async () => {
    await expect(await screen.findByLabelText('Loading playlists')).toBeInTheDocument()
  },
}

export const NoPlaylists: Story = { args: { playlists: [] } }

export const Adding: Story = { args: { busy: true } }
