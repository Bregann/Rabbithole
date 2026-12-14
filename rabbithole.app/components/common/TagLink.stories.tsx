import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn } from 'storybook/test'
import TagLink from './TagLink'

const meta = {
  component: TagLink,
  args: { label: 'Indie Pop', accessibilityLabel: 'Browse Indie Pop', onPress: fn() },
} satisfies Meta<typeof TagLink>

export default meta
type Story = StoryObj<typeof meta>

export const Genre: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('link', { name: 'Browse Indie Pop' }))
    await expect(args.onPress).toHaveBeenCalledOnce()
  },
}

export const Year: Story = { args: { label: '2024', accessibilityLabel: 'Browse 2024' } }
