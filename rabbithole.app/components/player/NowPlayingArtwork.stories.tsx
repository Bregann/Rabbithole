import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import NowPlayingArtwork from './NowPlayingArtwork'

const meta = {
  component: NowPlayingArtwork,
  args: { coverArtId: 'al-1', size: 300 },
} satisfies Meta<typeof NowPlayingArtwork>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {}

export const NoCover: Story = { args: { coverArtId: null } }

export const Small: Story = { args: { size: 220 } }
