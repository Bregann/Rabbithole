import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn } from 'storybook/test'
import TopArtistTile from './TopArtistTile'

const meta = {
  component: TopArtistTile,
  args: { name: 'The Lowlands', meta: '86 PLAYS THIS MONTH', coverArtId: 'ar-1', inLibrary: true, width: 160, onPress: fn() },
} satisfies Meta<typeof TopArtistTile>

export default meta
type Story = StoryObj<typeof meta>

export const InLibrary: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('link', { name: 'The Lowlands 86 PLAYS THIS MONTH' }))
    await expect(args.onPress).toHaveBeenCalledOnce()
  },
}

/** Not in the library, but the artist graph can start from it */
export const Explorable: Story = {
  args: { name: 'Fenwick Lane', coverArtId: null, inLibrary: false, explorable: true },
  play: async ({ canvas }) => {
    await expect(canvas.getByRole('link', { name: 'Fenwick Lane NOT IN YOUR LIBRARY · EXPLORE' })).toBeVisible()
  },
}

/** Not in the library and nowhere to go: it isn't a link */
export const Missing: Story = {
  args: { name: 'Fenwick Lane', coverArtId: null, inLibrary: false },
  play: async ({ canvas }) => {
    await expect(canvas.queryByRole('link')).toBeNull()
  },
}
