import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn } from 'storybook/test'
import EpisodeToolbar from './EpisodeToolbar'

const meta = {
  component: EpisodeToolbar,
  args: { filter: 'all', sort: 'newest', onFilterChange: fn(), onSortPress: fn() },
} satisfies Meta<typeof EpisodeToolbar>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await expect(canvas.getByRole('button', { name: 'All' })).toHaveAttribute('aria-pressed', 'true')
    await userEvent.click(canvas.getByRole('button', { name: 'Unplayed' }))
    await expect(args.onFilterChange).toHaveBeenCalledWith('unplayed')
    await userEvent.click(canvas.getByRole('button', { name: /Change sort/ }))
    await expect(args.onSortPress).toHaveBeenCalledOnce()
  },
}

export const Played: Story = { args: { filter: 'played', sort: 'oldest' } }

export const ByEpisodeNumber: Story = { args: { sort: 'numberDescending' } }

export const Phone: Story = { globals: { viewport: { value: 'phone' } }, args: { sort: 'numberDescending' } }
