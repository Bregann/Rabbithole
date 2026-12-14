import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { View } from 'react-native'
import MiniPlayerProgress from './MiniPlayerProgress'

const meta = {
  component: MiniPlayerProgress,
  // It runs along the bottom of the mini player
  decorators: [(Story) => <View style={{ width: 360, height: 60 }}><Story /></View>],
  parameters: { world: { progress: { position: 74, duration: 222 } } },
} satisfies Meta<typeof MiniPlayerProgress>

export default meta
type Story = StoryObj<typeof meta>

export const PartWay: Story = {}

export const Start: Story = { parameters: { world: { progress: { position: 0, duration: 222 } } } }

/** Before the length is known the bar stays empty */
export const UnknownLength: Story = { parameters: { world: { progress: { position: 12, duration: 0 } } } }
