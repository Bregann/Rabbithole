import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { remoteDevice, song } from '../../.storybook/world/sampleData'
import { worldActions } from '../../.storybook/world/world'
import { expect, screen } from 'storybook/test'
import RemoteControl from './RemoteControl'

const devices = [remoteDevice(), remoteDevice({ deviceId: 'device-phone', name: 'Pixel 9', kind: 'Android', currentSong: null, isPlaying: false })]

const meta = {
  component: RemoteControl,
  parameters: { world: { remote: { devices }, player: { queue: [song()], index: 0, isPlaying: true } } },
} satisfies Meta<typeof RemoteControl>

export default meta
type Story = StoryObj<typeof meta>

/** The button opens the list, and picking a device takes control of it */
export const OtherDevices: Story = {
  play: async ({ canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Your devices' }))
    await userEvent.click(await screen.findByRole('radio', { name: /Pixel 9/ }))
    await expect(worldActions.remote.chooseDevice).toHaveBeenCalledWith('device-phone')
  },
}

export const Controlling: Story = {
  parameters: { world: { remote: { devices, controlled: devices[0] } } },
  play: async ({ canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Controlling another device' }))
    await userEvent.click(await screen.findByRole('radio', { name: /This device/ }))
    await expect(worldActions.remote.chooseThisDevice).toHaveBeenCalledOnce()
  },
}

/** No other device signed in: nothing at all */
export const Alone: Story = {
  parameters: { world: { remote: { devices: [] } } },
  play: async ({ canvas }) => {
    await expect(canvas.queryByRole('button')).toBeNull()
  },
}
