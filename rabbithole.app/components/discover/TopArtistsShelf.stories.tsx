import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { artists } from '../../.storybook/world/sampleData'
import { expect, fn } from 'storybook/test'
import TopArtistsShelf from './TopArtistsShelf'

const meta = {
  component: TopArtistsShelf,
  args: {
    artists: [
      { name: 'The Lowlands', listenCount: 86, libraryArtist: artists[0] },
      { name: 'Fenwick Lane', listenCount: 41, libraryArtist: null },
      { name: 'Marlow Pike', listenCount: 37, libraryArtist: artists[1] },
      { name: 'Neon Orchard', listenCount: 12, libraryArtist: artists[2] },
    ],
    onOpenArtist: fn(),
    onExploreArtist: fn(),
  },
} satisfies Meta<typeof TopArtistsShelf>

export default meta
type Story = StoryObj<typeof meta>

/** Library artists open their page; the rest open the artist graph */
export const Grid: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(await canvas.findByRole('link', { name: /^Marlow Pike/ }))
    await expect(args.onOpenArtist).toHaveBeenCalledWith('ar-2')
    await userEvent.click(canvas.getByRole('link', { name: /^Fenwick Lane/ }))
    await expect(args.onExploreArtist).toHaveBeenCalledWith('Fenwick Lane')
  },
}

export const NoGraph: Story = { args: { onExploreArtist: undefined } }

export const PhoneShelf: Story = { args: { tileWidth: 134 }, globals: { viewport: { value: 'phone' } } }
