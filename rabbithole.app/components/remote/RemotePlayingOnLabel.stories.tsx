import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import RemotePlayingOnLabel from './RemotePlayingOnLabel'

const meta = {
  component: RemotePlayingOnLabel,
  args: { deviceName: 'Living room PC' },
} satisfies Meta<typeof RemotePlayingOnLabel>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {}

export const LongName: Story = { args: { deviceName: 'Ben\'s Pixel 9 Pro in the kitchen drawer' } }
