import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn } from 'storybook/test'
import DecadeRow from './DecadeRow'

const meta = {
  component: DecadeRow,
  args: {
    decade: {
      decade: 1990,
      albumCount: 42,
      coverArtIds: ['al-6', 'al-2', 'al-4', 'al-3'],
      years: [1991, 1993, 1994, 1997, 1998, 1999].map((year, i) => ({ year, albumCount: 3 + i })),
    },
    compact: false,
    onOpenDecade: fn(),
    onOpenYear: fn(),
  },
} satisfies Meta<typeof DecadeRow>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('link', { name: /The 1990s/ }))
    await expect(args.onOpenDecade).toHaveBeenCalledOnce()
    await userEvent.click(canvas.getByRole('button', { name: '1997' }))
    await expect(args.onOpenYear).toHaveBeenCalledWith(1997)
  },
}

/** One album in the decade: a single cover */
export const OneAlbum: Story = {
  args: { decade: { decade: 1970, albumCount: 1, coverArtIds: ['al-5'], years: [{ year: 1975, albumCount: 1 }] } },
}

export const Phone: Story = { args: { compact: true }, globals: { viewport: { value: 'phone' } } }
