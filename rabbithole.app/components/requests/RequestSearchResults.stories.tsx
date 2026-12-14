import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { requestableAlbum, requestableArtist } from '../../.storybook/world/sampleData'
import { expect, fn } from 'storybook/test'
import RequestSearchResults from './RequestSearchResults'

const results = {
  artists: [requestableArtist(), requestableArtist({ foreignArtistId: 'mb-artist-2', name: 'Marlow', disambiguation: 'US singer', artistType: 'Person', genres: ['Folk'] })],
  albums: [requestableAlbum(), requestableAlbum({ foreignAlbumId: 'mb-album-2', title: 'Low Tide', year: 2021, libraryAlbumId: 'al-9' })],
}

const meta = {
  component: RequestSearchResults,
  args: {
    query: 'marlow',
    results,
    loading: false,
    error: null,
    canRequest: true,
    pendingId: null,
    onRequestAlbum: fn(),
    onChooseRelease: fn(),
    onOpenArtist: fn(),
    onOpenLibraryAlbum: fn(),
  },
} satisfies Meta<typeof RequestSearchResults>

export default meta
type Story = StoryObj<typeof meta>

/** Artists first, then albums */
export const Results: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('link', { name: /US singer/ }))
    await expect(args.onOpenArtist).toHaveBeenCalledWith('mb-artist-2')
    await userEvent.click(canvas.getByRole('button', { name: 'Request' }))
    await expect(args.onRequestAlbum).toHaveBeenCalledWith(results.albums[0])
  },
}

export const AlbumsOnly: Story = { args: { results: { artists: [], albums: results.albums } } }

export const Loading: Story = { args: { results: undefined, loading: true } }

export const NothingFound: Story = {
  args: { results: { artists: [], albums: [] } },
  play: async ({ canvas }) => {
    await expect(canvas.getByText('Nothing found')).toBeVisible()
  },
}

export const Failed: Story = { args: { results: undefined, error: new Error('Lidarr didn\'t answer. Try again in a minute.') } }

/** Under two letters, nothing is searched */
export const TooShort: Story = {
  args: { query: 'm' },
  play: async ({ canvas }) => {
    await expect(canvas.queryByRole('link')).toBeNull()
  },
}
