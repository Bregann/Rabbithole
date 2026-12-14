import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { View } from 'react-native'
import { expect, fn } from 'storybook/test'
import RemoteDeviceRow from './RemoteDeviceRow'

const meta = {
  component: RemoteDeviceRow,
  args: { icon: 'laptop', name: 'Desktop on Windows', subtitle: 'Harbour Lights · The Lowlands', selected: false, onPress: fn() },
  // A row is one choice in the picker's group
  decorators: [(Story) => <View accessibilityRole="radiogroup" accessibilityLabel="Your devices" style={{ width: 360 }}><Story /></View>],
} satisfies Meta<typeof RemoteDeviceRow>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {
  play: async ({ args, canvas, userEvent }) => {
    const row = canvas.getByRole('radio', { name: /Desktop on Windows/ })
    await expect(row).not.toBeChecked()
    await userEvent.click(row)
    await expect(args.onPress).toHaveBeenCalledOnce()
  },
}

/** The device in charge */
export const Selected: Story = {
  args: { selected: true },
  play: async ({ canvas }) => {
    await expect(canvas.getByRole('radio', { name: /Desktop on Windows/ })).toBeChecked()
  },
}

export const NotPlaying: Story = { args: { icon: 'phone', name: 'Pixel 9', subtitle: 'Not playing' } }
