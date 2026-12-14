import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn } from 'storybook/test'
import ListRow from './ListRow'

const meta = {
  component: ListRow,
  args: { title: 'Late Night Drives', meta: '8 SONGS · 29 MIN', coverArtId: 'pl-1', fallbackIcon: 'playlists', onPress: fn(), onMore: fn() },
} satisfies Meta<typeof ListRow>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {
  play: async ({ args, canvas, userEvent }) => {
    const row = canvas.getByRole('link', { name: /Late Night Drives/ })
    await userEvent.click(row)
    await expect(args.onPress).toHaveBeenCalledOnce()
    await userEvent.pointer({ keys: '[MouseRight]', target: row })
    await expect(args.onMore).toHaveBeenCalledOnce()
  },
}

export const Artist: Story = { args: { title: 'The Lowlands', meta: '3 ALBUMS', coverArtId: 'ar-1', round: true, fallbackIcon: 'person' } }

export const Current: Story = { args: { isCurrent: true } }

export const NoCover: Story = { args: { coverArtId: null } }

export const LongTitle: Story = { args: { title: 'Everything I played on the long drive north to my grandmother\'s house in the summer of 2019' } }
