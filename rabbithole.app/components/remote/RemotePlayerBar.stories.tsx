import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { remoteDevice } from '../../.storybook/world/sampleData'
import { View } from 'react-native'
import { expect, fn } from 'storybook/test'
import RemotePlayerBar from './RemotePlayerBar'

const meta = {
  component: RemotePlayerBar,
  args: { device: remoteDevice({ name: 'Pixel 9', kind: 'Android', isPlaying: false }), onCommand: fn() },
  decorators: [(Story) => <View style={{ flex: 1, justifyContent: 'flex-end', margin: -24 }}><Story /></View>],
  parameters: { world: { remote: { devices: [remoteDevice({ name: 'Pixel 9', kind: 'Android' })] } } },
} satisfies Meta<typeof RemotePlayerBar>

export default meta
type Story = StoryObj<typeof meta>

/** The buttons send commands to the other device */
export const Paused: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Play' }))
    await expect(args.onCommand).toHaveBeenCalledWith('Play')
    await userEvent.click(canvas.getByRole('button', { name: 'Next' }))
    await expect(args.onCommand).toHaveBeenLastCalledWith('Next')
  },
}

export const Playing: Story = { args: { device: remoteDevice({ name: 'Pixel 9', kind: 'Android', isPlaying: true, receivedAt: Date.now() }) } }

export const NothingPlaying: Story = { args: { device: remoteDevice({ name: 'Pixel 9', kind: 'Android', currentSong: null, isPlaying: false }) } }
