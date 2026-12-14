import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn } from 'storybook/test'
import HomeHeader from './HomeHeader'

const meta = {
  component: HomeHeader,
  args: {
    greeting: 'Good evening, Ben',
    username: 'ben',
    stats: { songCount: 12_480, albumCount: 1_032, artistCount: 488, newThisWeekCount: 14 },
    compact: false,
    shufflingSource: null,
    onShuffle: fn(),
    onOpenAccount: fn(),
  },
} satisfies Meta<typeof HomeHeader>

export default meta
type Story = StoryObj<typeof meta>

export const Desktop: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Shuffle liked' }))
    await expect(args.onShuffle).toHaveBeenCalledWith('Liked')
  },
}

/** The phone header has the account badge beside the greeting */
export const Phone: Story = {
  args: { compact: true },
  globals: { viewport: { value: 'phone' } },
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Account and settings for ben' }))
    await expect(args.onOpenAccount).toHaveBeenCalledOnce()
  },
}

export const Shuffling: Story = { args: { shufflingSource: 'Library' } }

/** Before the stats arrive the line keeps its height */
export const LoadingStats: Story = { args: { stats: undefined } }
