import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { requestArtist, requestArtistAlbum } from '../../.storybook/world/sampleData'
import { expect, fn } from 'storybook/test'
import RequestArtistHeader from './RequestArtistHeader'

const meta = {
  component: RequestArtistHeader,
  args: {
    artist: requestArtist(),
    compact: false,
    monitoring: false,
    requestingEverything: false,
    onMonitor: fn(),
    onRequestEverything: fn(),
    onOpenLibraryArtist: fn(),
    onOpenLidarr: fn(),
  },
} satisfies Meta<typeof RequestArtistHeader>

export default meta
type Story = StoryObj<typeof meta>

export const NewToLidarr: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Monitor new releases' }))
    await expect(args.onMonitor).toHaveBeenCalledOnce()
    await userEvent.click(canvas.getByRole('button', { name: 'Download everything' }))
    await expect(args.onRequestEverything).toHaveBeenCalledOnce()
  },
}

/** The overview opens up with More */
export const Overview: Story = {
  play: async ({ canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'MORE' }))
    await expect(canvas.getByRole('button', { name: 'LESS' })).toBeVisible()
  },
}

/** Monitored, everything requested, in the library, and an admin sees the Lidarr link */
export const AllDone: Story = {
  args: { artist: requestArtist({ monitored: true, monitoringNewReleases: true, requestId: 3, libraryArtistId: 'ar-1', lidarrUrl: 'https://lidarr.local/artist/marlow-pike' }) },
  play: async ({ args, canvas, userEvent }) => {
    await expect(canvas.getByRole('button', { name: 'Monitoring new releases' })).toHaveAttribute('aria-disabled', 'true')
    await userEvent.click(canvas.getByRole('button', { name: 'Open in Lidarr' }))
    await expect(args.onOpenLidarr).toHaveBeenCalledWith('https://lidarr.local/artist/marlow-pike')
    await userEvent.click(canvas.getByRole('button', { name: 'In your library' }))
    await expect(args.onOpenLibraryArtist).toHaveBeenCalledWith('ar-1')
  },
}

/** Only unmonitored albums are missing, which Download everything leaves alone */
export const OnlyUnmonitoredMissing: Story = {
  args: { artist: requestArtist({ albums: [requestArtistAlbum({ monitored: false })] }) },
  play: async ({ canvas }) => {
    await expect(canvas.getByRole('button', { name: 'Download everything' })).toHaveAttribute('aria-disabled', 'true')
  },
}

export const Working: Story = { args: { monitoring: true, requestingEverything: true } }

export const NoOverview: Story = { args: { artist: requestArtist({ overview: null, disambiguation: null, genres: [], artistType: null }) } }

export const Phone: Story = { globals: { viewport: { value: 'phone' } }, args: { compact: true } }
