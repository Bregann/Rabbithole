import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { castDevices } from '../../.storybook/world/sampleData'
import { expect, fn, screen, userEvent } from 'storybook/test'
import CastDevicePicker from './CastDevicePicker'

const meta = {
  component: CastDevicePicker,
  args: {
    visible: true,
    devices: castDevices,
    status: 'idle',
    current: null,
    onSelectDevice: fn(),
    onSelectThisDevice: fn(),
    onClose: fn(),
  },
} satisfies Meta<typeof CastDevicePicker>

export default meta
type Story = StoryObj<typeof meta>

// The sheet is a modal, drawn outside the story's root, so these look through the whole page

export const ThisDevice: Story = {
  play: async ({ args }) => {
    await userEvent.click(await screen.findByRole('radio', { name: 'Kitchen' }))
    await expect(args.onSelectDevice).toHaveBeenCalledWith(castDevices[2])
  },
}

export const Connecting: Story = {
  args: { status: 'connecting', current: castDevices[0] },
  play: async () => {
    await expect(await screen.findByText('Living Room · connecting…')).toBeVisible()
  },
}

export const Connected: Story = {
  args: { status: 'connected', current: castDevices[1] },
  play: async ({ args }) => {
    await expect(await screen.findByRole('radio', { name: 'Bedroom TV' })).toBeChecked()
    await userEvent.click(screen.getByRole('radio', { name: 'This device' }))
    await expect(args.onSelectThisDevice).toHaveBeenCalledOnce()
  },
}

/** The device in use stays listed while discovery hasn't found it again */
export const CurrentNotFoundYet: Story = {
  args: { devices: [], status: 'connected', current: castDevices[3] },
  play: async () => {
    await expect(await screen.findByRole('radio', { name: 'Study Amp' })).toBeVisible()
  },
}

export const NothingFound: Story = { args: { devices: [] } }
