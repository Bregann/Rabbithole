import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { View } from 'react-native'
import Cover from './Cover'

const meta = { component: Cover, args: { coverArtId: 'al-1', size: 120 } } satisfies Meta<typeof Cover>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {}

export const Small: Story = { args: { size: 40, radius: 4 } }

export const Round: Story = { args: { coverArtId: 'ar-1', radius: 60 } }

/** e.g. "E" on explicit tracks, or a count */
export const WithBadge: Story = { args: { badge: '12' } }

export const NoArt: Story = { args: { coverArtId: null, fallbackIcon: 'disc' } }

export const NoArtPlaylist: Story = { args: { coverArtId: null, fallbackIcon: 'playlists' } }

/** No size: fills its parent's width */
export const FillsWidth: Story = {
  args: { size: undefined, requestSize: 300 },
  decorators: [(Story) => <View style={{ width: 220 }}><Story /></View>],
}
