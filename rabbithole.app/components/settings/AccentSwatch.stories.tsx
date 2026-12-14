import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { AccentName, accentLabels } from '@/constants/theme'
import { View } from 'react-native'
import { expect, fn } from 'storybook/test'
import AccentSwatch from './AccentSwatch'

const meta = {
  component: AccentSwatch,
  args: { accent: 'teal', themeName: 'dark', selected: false, onPress: fn() },
  // A swatch is one choice in the settings page's group
  decorators: [(Story) => <View accessibilityRole="radiogroup" accessibilityLabel="Accent" style={{ padding: 24, alignItems: 'flex-start' }}><Story /></View>],
} satisfies Meta<typeof AccentSwatch>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {
  play: async ({ args, canvas, userEvent }) => {
    const swatch = canvas.getByRole('radio', { name: 'Teal accent' })
    await expect(swatch).not.toBeChecked()
    await userEvent.click(swatch)
    await expect(args.onPress).toHaveBeenCalledOnce()
  },
}

export const Selected: Story = {
  args: { selected: true },
  play: async ({ canvas }) => {
    await expect(canvas.getByRole('radio', { name: 'Teal accent' })).toBeChecked()
  },
}

/** Every accent, in the dark theme's shades */
export const AllAccents: Story = {
  render: (args) => (
    <View style={{ flexDirection: 'row', gap: 12 }}>
      {(Object.keys(accentLabels) as AccentName[]).map((accent) => (
        <AccentSwatch key={accent} {...args} accent={accent} selected={accent === 'red'} />
      ))}
    </View>
  ),
}

/** The light theme has its own shades of each accent */
export const LightShades: Story = { ...AllAccents, args: { themeName: 'light' } }
