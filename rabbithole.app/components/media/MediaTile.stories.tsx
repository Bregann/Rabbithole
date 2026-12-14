import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn } from 'storybook/test'
import MediaTile from './MediaTile'

const meta = {
  component: MediaTile,
  args: { title: 'Paper Moons', subtitle: 'The Lowlands', meta: '2024', coverArtId: 'al-1', width: 170, onPress: fn(), onMore: fn() },
} satisfies Meta<typeof MediaTile>

export default meta
type Story = StoryObj<typeof meta>

export const Album: Story = {
  play: async ({ args, canvas, userEvent }) => {
    const tile = canvas.getByRole('link', { name: /Paper Moons/ })
    await userEvent.click(tile)
    await expect(args.onPress).toHaveBeenCalledOnce()
    await userEvent.pointer({ keys: '[MouseRight]', target: tile })
    await expect(args.onMore).toHaveBeenCalledOnce()
  },
}

export const Artist: Story = { args: { title: 'The Lowlands', subtitle: 'Artist', meta: null, coverArtId: 'ar-1', round: true, fallbackIcon: 'person' } }

export const WithBadge: Story = { args: { badge: 'NEW' } }

/** A podcast or audiobook part way through */
export const WithProgress: Story = { args: { title: 'The Lantern Keeper', subtitle: 'Ada Wren', meta: null, coverArtId: 'audiobook-1', fallbackIcon: 'book', progress: 0.42 } }

export const NoCover: Story = { args: { coverArtId: null } }

export const LongNames: Story = { args: { title: 'Songs for the Long Drive North (Deluxe Edition)', subtitle: 'The Lowlands, Marlow Pike and the Harbour Wall Orchestra' } }
