import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import PlayingOnLabel from './PlayingOnLabel'

const meta = {
  component: PlayingOnLabel,
  args: { deviceName: 'Living Room', connecting: false },
} satisfies Meta<typeof PlayingOnLabel>

export default meta
type Story = StoryObj<typeof meta>

export const Playing: Story = {}

export const Connecting: Story = { args: { connecting: true } }

export const LongName: Story = { args: { deviceName: 'Upstairs landing speaker group (all rooms)' } }
