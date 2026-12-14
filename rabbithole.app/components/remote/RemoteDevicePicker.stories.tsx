import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { remoteDevice, song } from '../../.storybook/world/sampleData'
import { expect, fn, screen, userEvent } from 'storybook/test'
import RemoteDevicePicker from './RemoteDevicePicker'

const devices = [
  remoteDevice(),
  remoteDevice({ deviceId: 'device-phone', name: 'Pixel 9', kind: 'Android', currentSong: null, isPlaying: false }),
  remoteDevice({ deviceId: 'device-web', name: 'Firefox on Linux', kind: 'Web', currentSong: song({ title: 'Paper Cranes' }), isPlaying: false }),
]

const meta = {
  component: RemoteDevicePicker,
  args: {
    visible: true,
    devices,
    controlledId: null,
    thisSong: song({ title: 'Driftwood' }),
    thisIsPlaying: true,
    onSelectDevice: fn(),
    onSelectThisDevice: fn(),
    onClose: fn(),
  },
} satisfies Meta<typeof RemoteDevicePicker>

export default meta
type Story = StoryObj<typeof meta>

// The sheet is a modal, drawn outside the story's root, so these look through the whole page

export const ThisDevice: Story = {
  play: async ({ args }) => {
    await expect(await screen.findByRole('radio', { name: /This device/ })).toBeChecked()
    await userEvent.click(screen.getByRole('radio', { name: /Pixel 9/ }))
    await expect(args.onSelectDevice).toHaveBeenCalledWith('device-phone')
  },
}

export const ControllingAnother: Story = {
  args: { controlledId: 'device-desktop' },
  play: async ({ args }) => {
    await userEvent.click(await screen.findByRole('radio', { name: /This device/ }))
    await expect(args.onSelectThisDevice).toHaveBeenCalledOnce()
  },
}

export const NothingHere: Story = { args: { thisSong: null, thisIsPlaying: false } }
