import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { requestableAlbum, requestableArtist } from '../../.storybook/world/sampleData'
import { expect, fn, screen, userEvent } from 'storybook/test'
import RequestModal from './RequestModal'

const meta = {
  component: RequestModal,
  args: {
    visible: true,
    title: 'Request Marlow Pike',
    note: null,
    text: 'marlow pike',
    allowance: null,
    query: 'marlow pike',
    results: { artists: [requestableArtist()], albums: [requestableAlbum()] },
    loading: false,
    error: null,
    canRequest: true,
    pendingId: null,
    onChangeText: fn(),
    onClose: fn(),
    onRequestAlbum: fn(),
    onChooseRelease: fn(),
    onOpenArtist: fn(),
    onOpenLibraryAlbum: fn(),
  },
} satisfies Meta<typeof RequestModal>

export default meta
type Story = StoryObj<typeof meta>

// The sheet is a modal, drawn outside the story's root, so these look through the whole page

export const Default: Story = {
  play: async ({ args }) => {
    await userEvent.click(await screen.findByRole('button', { name: 'Request' }))
    await expect(args.onRequestAlbum).toHaveBeenCalledOnce()
    await userEvent.click(screen.getByRole('button', { name: 'Done' }))
    await expect(args.onClose).toHaveBeenCalledOnce()
  },
}

/** A song from a made-for-you playlist comes as its whole album */
export const FromASong: Story = {
  args: {
    title: 'Request Glasshouse',
    note: 'Lidarr downloads whole albums, so this comes as Harbour Wall.',
    allowance: '2 OF 3 REQUESTS LEFT THIS WEEK',
    results: { artists: [], albums: [requestableAlbum()] },
  },
}

export const AllowanceUsed: Story = { args: { allowance: 'NO REQUESTS LEFT THIS WEEK', canRequest: false } }

export const Searching: Story = { args: { results: undefined, loading: true } }
