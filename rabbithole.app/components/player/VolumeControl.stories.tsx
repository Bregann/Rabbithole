import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { View } from 'react-native'
import { expect, fn } from 'storybook/test'
import VolumeControl from './VolumeControl'

const meta = {
  component: VolumeControl,
  args: { volume: 0.7, onChange: fn(), onChanging: fn() },
  decorators: [(Story) => <View style={{ width: 200 }}><Story /></View>],
} satisfies Meta<typeof VolumeControl>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {
  play: async ({ canvas }) => {
    await expect(canvas.getByRole('slider', { name: 'Volume' })).toHaveAttribute('aria-valuenow', '70')
  },
}

/** Muted: the speaker shows it */
export const Muted: Story = { args: { volume: 0 } }

export const Full: Story = { args: { volume: 1 } }
