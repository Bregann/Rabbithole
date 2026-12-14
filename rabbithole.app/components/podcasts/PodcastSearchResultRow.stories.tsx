import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { PodcastSearchResultItem } from '@/interfaces/api/podcasts/SearchPodcastsDto'
import { expect, fn } from 'storybook/test'
import PodcastSearchResultRow from './PodcastSearchResultRow'

const result: PodcastSearchResultItem = {
  feedUrl: 'https://feeds.mock.rabbithole/night-shift.xml',
  title: 'Night Shift',
  author: 'Harbour Radio',
  imageUrl: null,
  podcastId: null,
  isSubscribed: false,
}

const meta = {
  component: PodcastSearchResultRow,
  args: { result, busy: false, opening: false, onOpen: fn(), onFollow: fn() },
} satisfies Meta<typeof PodcastSearchResultRow>

export default meta
type Story = StoryObj<typeof meta>

export const NotFollowed: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Follow' }))
    await expect(args.onFollow).toHaveBeenCalledOnce()
    await userEvent.click(canvas.getByRole('link', { name: /Night Shift/ }))
    await expect(args.onOpen).toHaveBeenCalledOnce()
  },
}

/** Already followed in the household: the button opens it instead */
export const Followed: Story = {
  args: { result: { ...result, podcastId: 4, isSubscribed: true } },
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Following' }))
    await expect(args.onOpen).toHaveBeenCalledOnce()
    await expect(args.onFollow).not.toHaveBeenCalled()
  },
}

export const Following: Story = { args: { busy: true } }

export const Opening: Story = {
  args: { opening: true },
  play: async ({ canvas }) => {
    await expect(canvas.getByRole('link', { name: /Night Shift/ })).toHaveAttribute('aria-busy', 'true')
  },
}

export const NoAuthor: Story = { args: { result: { ...result, author: null, title: 'A very long podcast title that keeps going well past the edge of the row' } } }
