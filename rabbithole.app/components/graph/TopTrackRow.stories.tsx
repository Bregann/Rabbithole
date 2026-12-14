import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { topTracks } from '../../.storybook/world/sampleData'
import { expect, fn } from 'storybook/test'
import TopTrackRow from './TopTrackRow'

const meta = {
  component: TopTrackRow,
  args: { track: topTracks[0], playing: false, onTogglePreview: fn(), onRequestAlbum: fn() },
} satisfies Meta<typeof TopTrackRow>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Preview Glass Harbour' }))
    await expect(args.onTogglePreview).toHaveBeenCalledOnce()
    await userEvent.click(canvas.getByRole('button', { name: 'Request Weather Reports, the album with Glass Harbour' }))
    await expect(args.onRequestAlbum).toHaveBeenCalledOnce()
  },
}

export const Playing: Story = {
  args: { playing: true },
  play: async ({ canvas }) => {
    await expect(canvas.getByRole('button', { name: 'Stop the preview of Glass Harbour' })).toBeVisible()
  },
}

/** Deezer has no preview for it, so play is off */
export const NoPreview: Story = {
  args: { track: topTracks[3] },
  play: async ({ canvas }) => {
    await expect(canvas.getByRole('button', { name: /Preview Last Ferry/ })).toHaveAttribute('aria-disabled', 'true')
  },
}

export const NoRequests: Story = { args: { onRequestAlbum: undefined } }
