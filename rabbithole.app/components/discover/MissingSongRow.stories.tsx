import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { coverArtUrl } from '@/helpers/api/mediaUrls'
import { expect, fn } from 'storybook/test'
import MissingSongRow from './MissingSongRow'

const meta = {
  component: MissingSongRow,
  args: {
    title: 'Glass Harbour',
    artistName: 'Fenwick Lane',
    albumName: 'Weather Reports',
    durationSeconds: 214,
    coverUrl: coverArtUrl('deezer-glass-harbour', 80),
    onRequest: fn(),
  },
} satisfies Meta<typeof MissingSongRow>

export default meta
type Story = StoryObj<typeof meta>

export const Requestable: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Request Weather Reports, the album with Glass Harbour' }))
    await expect(args.onRequest).toHaveBeenCalledOnce()
  },
}

/** Without Lidarr there's nothing to press */
export const NoRequests: Story = {
  args: { onRequest: undefined },
  play: async ({ canvas }) => {
    await expect(canvas.queryByRole('button')).toBeNull()
  },
}

/** ListenBrainz doesn't always know the album, length or cover */
export const LittleKnown: Story = { args: { albumName: null, durationSeconds: null, coverUrl: null } }

export const Phone: Story = { globals: { viewport: { value: 'phone' } } }
