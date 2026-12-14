import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { ThemeName, themePalettes } from '@/constants/theme'
import { View } from 'react-native'
import { expect, fn } from 'storybook/test'
import ThemeSwatch from './ThemeSwatch'

const meta = {
  component: ThemeSwatch,
  args: { name: 'midnight', accent: 'red', selected: false, onPress: fn() },
  // A swatch is one choice in the settings page's group
  decorators: [(Story) => <View accessibilityRole="radiogroup" accessibilityLabel="Theme" style={{ padding: 24, alignItems: 'flex-start' }}><Story /></View>],
} satisfies Meta<typeof ThemeSwatch>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {
  play: async ({ args, canvas, userEvent }) => {
    const swatch = canvas.getByRole('radio', { name: 'Midnight theme' })
    await expect(swatch).not.toBeChecked()
    await userEvent.click(swatch)
    await expect(args.onPress).toHaveBeenCalledOnce()
  },
}

export const Selected: Story = {
  args: { selected: true },
  play: async ({ canvas }) => {
    await expect(canvas.getByRole('radio', { name: 'Midnight theme' })).toBeChecked()
  },
}

/** Every theme, each drawn in its own colours whatever the page's theme */
export const AllThemes: Story = {
  render: (args) => (
    <View style={{ flexDirection: 'row', gap: 12, flexWrap: 'wrap' }}>
      {(Object.keys(themePalettes) as ThemeName[]).map((name) => (
        <ThemeSwatch key={name} {...args} name={name} selected={name === 'dark'} />
      ))}
    </View>
  ),
}
