import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn, userEvent, within } from 'storybook/test'
import { View } from 'react-native'
import CastDeviceOption from './CastDeviceOption'

const meta = {
  component: CastDeviceOption,
  args: { icon: 'speaker', name: 'Living Room', detail: 'Chromecast · Google Nest Mini', selected: false, onPress: fn() },
  // A radio button belongs in a radio group
  decorators: [(Story) => <View accessibilityRole="radiogroup" accessibilityLabel="Play on"><Story /></View>],
} satisfies Meta<typeof CastDeviceOption>

export default meta
type Story = StoryObj<typeof meta>

export const Speaker: Story = {
  play: async ({ args, canvasElement }) => {
    const option = within(canvasElement).getByRole('radio', { name: 'Living Room, Chromecast · Google Nest Mini' })
    await expect(option).not.toBeChecked()
    await userEvent.click(option)
    await expect(args.onPress).toHaveBeenCalledOnce()
  },
}

export const Selected: Story = {
  args: { icon: 'tv', name: 'Bedroom TV', detail: 'DLNA · LG webOS TV', selected: true },
  play: async ({ canvasElement }) => {
    await expect(within(canvasElement).getByRole('radio', { name: /^Bedroom TV/ })).toBeChecked()
  },
}

export const Connecting: Story = {
  args: { name: 'Kitchen + 1', detail: 'Connecting…', selected: true },
}

export const LongName: Story = {
  args: { name: 'The speaker in the back bedroom by the window that nobody uses', detail: 'DLNA · Denon AVR-X1600H DAB' },
}
