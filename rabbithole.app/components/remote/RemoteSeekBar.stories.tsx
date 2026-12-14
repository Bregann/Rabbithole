import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { remoteDevice } from '../../.storybook/world/sampleData'
import { View } from 'react-native'
import { expect, fn } from 'storybook/test'
import RemoteSeekBar from './RemoteSeekBar'

const meta = {
  component: RemoteSeekBar,
  // Paused, so the position stays put
  args: { device: remoteDevice({ isPlaying: false, positionSeconds: 74 }), onSeek: fn() },
  decorators: [(Story) => <View style={{ width: 480 }}><Story /></View>],
} satisfies Meta<typeof RemoteSeekBar>

export default meta
type Story = StoryObj<typeof meta>

export const Paused: Story = {
  play: async ({ canvas }) => {
    await expect(canvas.getByText('1:14')).toBeVisible()
    await expect(canvas.getByRole('slider', { name: 'Seek' })).toHaveAttribute('aria-valuenow', '33')
  },
}

/** Playing: counted on here between the device's reports */
export const Playing: Story = { args: { device: remoteDevice({ isPlaying: true, positionSeconds: 74, receivedAt: Date.now() }) } }

export const NothingPlaying: Story = { args: { device: remoteDevice({ currentSong: null, isPlaying: false, positionSeconds: 0 }) } }
