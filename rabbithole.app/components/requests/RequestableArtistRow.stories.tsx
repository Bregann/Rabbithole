import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { artist, requestableArtist } from '../../.storybook/world/sampleData'
import { expect, fn } from 'storybook/test'
import RequestableArtistRow from './RequestableArtistRow'

const meta = {
  component: RequestableArtistRow,
  args: { artist: requestableArtist(), onOpen: fn() },
} satisfies Meta<typeof RequestableArtistRow>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('link', { name: /Marlow Pike/ }))
    await expect(args.onOpen).toHaveBeenCalledWith('mb-artist-1')
  },
}

export const InYourLibrary: Story = {
  args: { artist: requestableArtist({ libraryArtist: artist() }) },
  play: async ({ canvas }) => {
    await expect(canvas.getByText('IN YOUR LIBRARY')).toBeVisible()
  },
}

export const Requested: Story = { args: { artist: requestableArtist({ requestId: 4 }) } }

/** MusicBrainz knows nothing else about them */
export const NoDetails: Story = { args: { artist: requestableArtist({ artistType: null, disambiguation: null, genres: [] }) } }
