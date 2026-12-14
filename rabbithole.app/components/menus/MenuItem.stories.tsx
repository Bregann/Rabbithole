import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { ReactNode } from 'react'
import { View } from 'react-native'
import { expect, fn } from 'storybook/test'
import MenuItem from './MenuItem'

// A menu item belongs in a menu, and a choice in a radio group
const inMenu = (Story: () => ReactNode) => <View accessibilityRole="menu" accessibilityLabel="Harbour Lights" style={{ width: 320 }}><Story /></View>
const inGroup = (Story: () => ReactNode) => <View accessibilityRole="radiogroup" accessibilityLabel="Play on" style={{ width: 320 }}><Story /></View>

const meta = {
  component: MenuItem,
  args: { icon: 'playNext', label: 'Play next', onPress: fn() },
} satisfies Meta<typeof MenuItem>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {
  decorators: [inMenu],
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('menuitem', { name: 'Play next' }))
    await expect(args.onPress).toHaveBeenCalledOnce()
  },
}

export const Destructive: Story = { args: { icon: 'block', label: 'Not for me', destructive: true }, decorators: [inMenu] }

/** The small right-click menu's rows */
export const Compact: Story = { args: { compact: true }, decorators: [inMenu] }

/** With selected it's a choice, ticked when chosen */
export const Chosen: Story = {
  args: { icon: 'speaker', label: 'Living Room', selected: true },
  decorators: [inGroup],
  play: async ({ canvas }) => {
    await expect(canvas.getByRole('radio', { name: 'Living Room' })).toBeChecked()
  },
}

export const NotChosen: Story = {
  args: { icon: 'speaker', label: 'Kitchen', selected: false },
  decorators: [inGroup],
}
