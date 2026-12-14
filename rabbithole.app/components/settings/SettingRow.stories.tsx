import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import Button from '@/components/common/Button'
import { Switch, View } from 'react-native'
import { fn } from 'storybook/test'
import SettingRow from './SettingRow'

const meta = {
  component: SettingRow,
  args: {
    label: 'Not for me',
    hint: 'Songs and artists that radio, shuffle and Made for you leave out',
    children: <Button label="Manage" onPress={fn()} />,
  },
  decorators: [(Story) => <View style={{ maxWidth: 640, padding: 24 }}><Story /></View>],
} satisfies Meta<typeof SettingRow>

export default meta
type Story = StoryObj<typeof meta>

/** The control under the label */
export const Default: Story = {}

/** Switches sit beside the label */
export const Inline: Story = {
  args: {
    label: 'Follow system light and dark',
    hint: 'Uses Light when your device is in light mode',
    inline: true,
    children: <Switch value accessibilityLabel="Follow system light and dark" />,
  },
}

export const NoHint: Story = { args: { hint: undefined } }

export const Phone: Story = { globals: { viewport: { value: 'phone' } }, args: Inline.args }
