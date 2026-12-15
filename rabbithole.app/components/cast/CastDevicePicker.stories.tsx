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
    await userEvent.click(await screen.findByRole('radio', { name: 'Kitchen, Sonos · Sonos One' }))
    await expect(args.onSelectDevice).toHaveBeenCalledWith(castDevices[2])
  },
}

export const Connecting: Story = {
  args: { status: 'connecting', current: castDevices[0] },
  play: async () => {
    await expect(await screen.findByRole('radio', { name: 'Living Room, Connecting…' })).toBeChecked()
  },
}

export const Connected: Story = {
  args: { status: 'connected', current: castDevices[1] },
  play: async ({ args }) => {
    await expect(await screen.findByRole('radio', { name: /^Bedroom TV,/ })).toBeChecked()
    await userEvent.click(screen.getByRole('radio', { name: /^This device,/ }))
    await expect(args.onSelectThisDevice).toHaveBeenCalledOnce()
  },
}

/** The device in use stays listed while discovery hasn't found it again */
export const CurrentNotFoundYet: Story = {
  args: { devices: [], status: 'connected', current: castDevices[3] },
  play: async () => {
    await expect(await screen.findByRole('radio', { name: 'Study Amp, DLNA' })).toBeVisible()
  },
}

/** Each device says what it is, so a TV found over Chromecast and over DLNA shows as two clear choices */
export const SameNameTwice: Story = {
  args: {
    devices: [
      { id: 'chromecast-tv', kind: 'chromecast', name: 'Lounge TV', model: 'Chromecast built-in', hasScreen: true },
      { id: 'dlna-tv', kind: 'dlna', name: 'Lounge TV', model: 'LG webOS TV', hasScreen: true },
    ],
  },
  play: async () => {
    await expect(await screen.findByRole('radio', { name: 'Lounge TV, Chromecast · Chromecast built-in' })).toBeVisible()
    await expect(screen.getByRole('radio', { name: 'Lounge TV, DLNA · LG webOS TV' })).toBeVisible()
    await expect(screen.getByText('Still looking for more on your network…')).toBeVisible()
  },
}

export const NothingFound: Story = {
  args: { devices: [] },
  play: async () => {
    await expect(await screen.findByText('Looking for speakers and TVs on your network…')).toBeVisible()
  },
}
