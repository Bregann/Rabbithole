import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn } from 'storybook/test'
import MadeForYouTile from './MadeForYouTile'

const meta = {
  component: MadeForYouTile,
  args: { title: 'Weekly Exploration', subtitle: 'WEEKLY · 8 DEC', coverLabel: 'EXPLORE', coverVariant: 0, width: 160, onPress: fn() },
} satisfies Meta<typeof MadeForYouTile>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('link', { name: 'Weekly Exploration WEEKLY · 8 DEC' }))
    await expect(args.onPress).toHaveBeenCalledOnce()
  },
}

export const LongTitle: Story = { args: { title: 'Top Discoveries of 2025 for bregan', subtitle: 'YEARLY · 1 JAN', coverLabel: '2025', coverVariant: 3 } }
