import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { castDevices } from '../../.storybook/world/sampleData'
import { worldActions } from '../../.storybook/world/world'
import { expect, screen } from 'storybook/test'
import CastControl from './CastControl'

const meta = {
  component: CastControl,
  parameters: { world: { cast: { available: true, devices: castDevices, status: 'idle', device: null } } },
} satisfies Meta<typeof CastControl>

export default meta
type Story = StoryObj<typeof meta>

/** The button opens the picker, and picking a device connects to it */
export const Idle: Story = {
  play: async ({ canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Play on a speaker or TV' }))
    await userEvent.click(await screen.findByRole('radio', { name: /^Bedroom TV,/ }))
    await expect(worldActions.cast.connect).toHaveBeenCalledWith(castDevices[1])
  },
}

export const Casting: Story = {
  parameters: { world: { cast: { available: true, devices: castDevices, status: 'connected', device: castDevices[0] } } },
  play: async ({ canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Playing on another device' }))
    await userEvent.click(await screen.findByRole('radio', { name: /^This device,/ }))
    await expect(worldActions.cast.disconnect).toHaveBeenCalledOnce()
  },
}

/** Nothing at all where this platform can't cast */
export const Unavailable: Story = {
  parameters: { world: { cast: { available: false, devices: [], status: 'idle', device: null } } },
  play: async ({ canvas }) => {
    await expect(canvas.queryByRole('button')).toBeNull()
  },
}
