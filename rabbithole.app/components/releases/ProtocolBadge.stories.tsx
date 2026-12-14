import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { View } from 'react-native'
import ProtocolBadge from './ProtocolBadge'

const meta = {
  component: ProtocolBadge,
  args: { protocol: 'Soulseek' },
  decorators: [(Story) => <View style={{ padding: 24, alignItems: 'flex-start' }}><Story /></View>],
} satisfies Meta<typeof ProtocolBadge>

export default meta
type Story = StoryObj<typeof meta>

/** Filled, so it stands out in the list */
export const Soulseek: Story = {}

export const Torrent: Story = { args: { protocol: 'Torrent' } }

export const Usenet: Story = { args: { protocol: 'Usenet' } }

export const Other: Story = { args: { protocol: 'Other' } }
