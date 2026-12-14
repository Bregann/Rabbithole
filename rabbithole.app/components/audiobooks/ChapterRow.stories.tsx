import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn } from 'storybook/test'
import ChapterRow from './ChapterRow'

const meta = {
  component: ChapterRow,
  args: {
    chapter: { title: 'A Storm from the West', partId: 'bookpart-3', startSeconds: 0, bookStartSeconds: 1295, durationSeconds: 612 },
    number: 3,
    isCurrent: false,
    onPress: fn(),
  },
} satisfies Meta<typeof ChapterRow>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {}

export const Current: Story = {
  args: { isCurrent: true },
  play: async ({ canvas }) => {
    await expect(canvas.getByRole('button', { name: /A Storm from the West/ })).toHaveAttribute('aria-current', 'true')
  },
}

/** A long book: the times run past an hour */
export const HoursIn: Story = {
  args: { number: 41, chapter: { title: 'The Long Road Home', partId: 'bookpart-12', startSeconds: 2140, bookStartSeconds: 52_380, durationSeconds: 3_905 } },
}
