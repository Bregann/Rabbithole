import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { View } from 'react-native'
import { expect, fn } from 'storybook/test'
import GenreTile from './GenreTile'

const meta = {
  component: GenreTile,
  args: { genre: { name: 'Indie Pop', songCount: 1_240, albumCount: 96 }, onPress: fn() },
  decorators: [(Story) => <View style={{ width: 180 }}><Story /></View>],
} satisfies Meta<typeof GenreTile>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('link', { name: /Indie Pop/ }))
    await expect(args.onPress).toHaveBeenCalledOnce()
  },
}

export const One: Story = { args: { genre: { name: 'Sea Shanties', songCount: 1, albumCount: 1 } } }

/** Long names wrap onto two lines */
export const LongName: Story = { args: { genre: { name: 'Progressive Electronic Ambient Post-Rock', songCount: 38, albumCount: 4 } } }
