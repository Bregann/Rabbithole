import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { groupAlbumsByType } from '@/helpers/ui/requestArtistHelper'
import { requestArtistAlbums } from '../../.storybook/world/sampleData'
import { expect, fn } from 'storybook/test'
import RequestAlbumGroup from './RequestAlbumGroup'

const [albums, eps, singles] = groupAlbumsByType(requestArtistAlbums)

const meta = {
  component: RequestAlbumGroup,
  args: { group: albums, pendingId: null, onRequest: fn(), onChooseRelease: fn(), onOpenReleases: fn(), onOpenLibraryAlbum: fn() },
} satisfies Meta<typeof RequestAlbumGroup>

export default meta
type Story = StoryObj<typeof meta>

export const Albums: Story = {
  play: async ({ canvas }) => {
    await expect(canvas.getByRole('heading', { name: 'Albums' })).toBeVisible()
    await expect(canvas.getByText('1/3')).toBeVisible()
  },
}

/** Only the album being requested spins */
export const Requesting: Story = { args: { pendingId: 'mb-album-1' } }

export const EPs: Story = { args: { group: eps } }

export const Singles: Story = { args: { group: singles } }
