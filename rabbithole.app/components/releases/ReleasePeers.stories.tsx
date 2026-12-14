import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { release } from '../../.storybook/world/sampleData'
import { View } from 'react-native'
import { expect } from 'storybook/test'
import ReleasePeers from './ReleasePeers'

const meta = {
  component: ReleasePeers,
  args: { release: release({ protocol: 'Torrent', seeders: 14, leechers: 2 }) },
  decorators: [(Story) => <View style={{ padding: 24 }}><Story /></View>],
} satisfies Meta<typeof ReleasePeers>

export default meta
type Story = StoryObj<typeof meta>

export const Seeded: Story = {}

/** No seeders: it would never finish */
export const NoSeeders: Story = { args: { release: release({ protocol: 'Torrent', seeders: 0, leechers: 0 }) } }

/** Soulseek and Usenet have no peers to count */
export const NotATorrent: Story = {
  play: async ({ canvas }) => {
    await expect(canvas.getByText('—')).toBeVisible()
  },
  args: { release: release() },
}
