import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { remoteDevice } from '../../.storybook/world/sampleData'
import { View } from 'react-native'
import { expect, fn } from 'storybook/test'
import RemoteMiniPlayer from './RemoteMiniPlayer'

const meta = {
  component: RemoteMiniPlayer,
  args: { device: remoteDevice(), bottom: 16, onTogglePlay: fn() },
  globals: { viewport: { value: 'phone' } },
  decorators: [(Story) => <View style={{ flex: 1 }}><Story /></View>],
  parameters: { world: { remote: { devices: [remoteDevice()], controlled: remoteDevice() } } },
} satisfies Meta<typeof RemoteMiniPlayer>

export default meta
type Story = StoryObj<typeof meta>

export const Playing: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Pause Desktop on Windows' }))
    await expect(args.onTogglePlay).toHaveBeenCalledOnce()
  },
}

export const Paused: Story = { args: { device: remoteDevice({ isPlaying: false }) } }

/** The other device has nothing loaded: play is off */
export const NothingPlaying: Story = {
  args: { device: remoteDevice({ currentSong: null, isPlaying: false }) },
  play: async ({ canvas }) => {
    await expect(canvas.getByRole('button', { name: 'Play on Desktop on Windows' })).toHaveAttribute('aria-disabled', 'true')
  },
}
