import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { requestArtistAlbum, requestArtistAlbums } from '../../.storybook/world/sampleData'
import { expect, fn } from 'storybook/test'
import RequestArtistAlbumRow from './RequestArtistAlbumRow'

const meta = {
  component: RequestArtistAlbumRow,
  args: { album: requestArtistAlbums[0], pending: false, onRequest: fn(), onChooseRelease: fn(), onOpenReleases: fn(), onOpenLibraryAlbum: fn() },
} satisfies Meta<typeof RequestArtistAlbumRow>

export default meta
type Story = StoryObj<typeof meta>

/** Request lets Lidarr search; Search picks a release */
export const Missing: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Request' }))
    await expect(args.onRequest).toHaveBeenCalledWith(args.album)
    await userEvent.click(canvas.getByRole('button', { name: 'Search' }))
    await expect(args.onChooseRelease).toHaveBeenCalledWith(args.album)
  },
}

export const Requesting: Story = { args: { pending: true } }

export const Complete: Story = {
  args: { album: requestArtistAlbums[1] },
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'In your library' }))
    await expect(args.onOpenLibraryAlbum).toHaveBeenCalledWith('al-9')
  },
}

export const Downloading: Story = { args: { album: requestArtistAlbums[2] } }

/** Part there and requested: a release can still be chosen */
export const Partial: Story = {
  args: { album: requestArtistAlbums[3] },
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Choose release' }))
    await expect(args.onOpenReleases).toHaveBeenCalledWith(13)
  },
}

export const RequestedBySomeoneElse: Story = { args: { album: requestArtistAlbums[4] } }

export const LongTitle: Story = { args: { album: requestArtistAlbum({ title: 'Harbour Wall (Deluxe Edition, Remastered, with the BBC sessions and demos)' }) } }

export const Phone: Story = { globals: { viewport: { value: 'phone' } }, args: { album: requestArtistAlbums[3] } }
