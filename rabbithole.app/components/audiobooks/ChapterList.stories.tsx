import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn } from 'storybook/test'
import ChapterList from './ChapterList'

const titles = ['The Lighthouse', 'Salt and Rope', 'A Storm from the West', 'The Keeper\'s Log', 'Low Water', 'Lamps Out']

const chapters = titles.map((title, i) => ({
  title,
  partId: `bookpart-${i + 1}`,
  startSeconds: 0,
  bookStartSeconds: i * 1_480,
  durationSeconds: 1_480,
}))

const meta = {
  component: ChapterList,
  args: { chapters, currentIndex: 2, onPlay: fn() },
} satisfies Meta<typeof ChapterList>

export default meta
type Story = StoryObj<typeof meta>

export const Playing: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: /Low Water/ }))
    await expect(args.onPlay).toHaveBeenCalledWith(chapters[4])
  },
}

export const NotPlaying: Story = { args: { currentIndex: -1 } }

/** A single file with chapter marks: every chapter is in the same part */
export const OneFile: Story = {
  args: {
    chapters: titles.map((title, i) => ({ title, partId: 'bookpart-1', startSeconds: i * 1_480, bookStartSeconds: i * 1_480, durationSeconds: 1_480 })),
  },
}
