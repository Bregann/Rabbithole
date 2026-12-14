import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { RequestItem } from '@/interfaces/api/requests/GetRequestsDto'
import { expect, fn } from 'storybook/test'
import RequestRow from './RequestRow'

const album: RequestItem = {
  id: 7,
  kind: 'Album',
  artistName: 'Marlow Pike',
  albumTitle: 'Harbour Wall',
  coverUrl: null,
  requestedAt: '2026-12-12T18:30:00Z',
  status: 'Requested',
  progress: null,
  statusMessage: null,
}

const meta = { component: RequestRow, args: { request: album, onChooseRelease: fn() } } satisfies Meta<typeof RequestRow>

export default meta
type Story = StoryObj<typeof meta>

/** Lidarr is searching; the person can pick a release themselves */
export const Requested: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: /Choose release|Releases/ }))
    await expect(args.onChooseRelease).toHaveBeenCalledWith(7)
  },
}

export const Downloading: Story = { args: { request: { ...album, status: 'Downloading', progress: 0.63 } } }

/** Imported albums can't have their release changed, so there's no button */
export const Imported: Story = {
  args: { request: { ...album, status: 'Imported' } },
  play: async ({ canvas }) => {
    await expect(canvas.queryByRole('button', { name: /Choose release|Releases/ })).toBeNull()
  },
}

export const Failed: Story = { args: { request: { ...album, status: 'Failed', statusMessage: 'No release matched the quality profile' } } }

export const WholeArtist: Story = { args: { request: { ...album, kind: 'Artist', albumTitle: null } } }
