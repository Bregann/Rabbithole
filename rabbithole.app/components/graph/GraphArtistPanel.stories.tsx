import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { artistGraph, topTracks } from '../../.storybook/world/sampleData'
import { expect, fn } from 'storybook/test'
import GraphArtistPanel from './GraphArtistPanel'

const meta = {
  component: GraphArtistPanel,
  args: {
    artist: artistGraph.artists[1],
    tracks: topTracks,
    tracksError: null,
    playingTrackId: null,
    requestsEnabled: true,
    isCentre: false,
    onTogglePreview: fn(),
    onRequest: fn(),
    onRequestTrackAlbum: fn(),
    onOpenLibrary: fn(),
    onCentre: fn(),
  },
} satisfies Meta<typeof GraphArtistPanel>

export default meta
type Story = StoryObj<typeof meta>

/** Not in the library: request them, or move the graph to them */
export const NotInLibrary: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Request' }))
    await expect(args.onRequest).toHaveBeenCalledOnce()
    await userEvent.click(canvas.getByRole('button', { name: 'Explore from here' }))
    await expect(args.onCentre).toHaveBeenCalledOnce()
    await userEvent.click(canvas.getByRole('button', { name: 'Preview North Light' }))
    await expect(args.onTogglePreview).toHaveBeenCalledWith(32)
  },
}

export const InLibrary: Story = {
  args: { artist: artistGraph.artists[0] },
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Open in library' }))
    await expect(args.onOpenLibrary).toHaveBeenCalledWith('ar-2')
  },
}

export const Previewing: Story = { args: { playingTrackId: 31 } }

/** The starting artist can't be explored from again */
export const Centre: Story = {
  args: { artist: artistGraph.centre, isCentre: true },
  play: async ({ canvas }) => {
    await expect(canvas.queryByRole('button', { name: 'Explore from here' })).toBeNull()
  },
}

/** Without Lidarr there's nothing to request */
export const NoRequests: Story = { args: { requestsEnabled: false } }

export const LoadingTracks: Story = { args: { tracks: undefined } }

export const TracksFailed: Story = { args: { tracks: undefined, tracksError: new Error('Deezer didn\'t answer. Try again in a minute') } }

export const NoTracks: Story = { args: { tracks: [] } }

export const Phone: Story = { globals: { viewport: { value: 'phone' } } }
