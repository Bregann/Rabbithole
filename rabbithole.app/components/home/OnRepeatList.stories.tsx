import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { albumSongs } from '../../.storybook/world/sampleData'
import { expect, fn } from 'storybook/test'
import OnRepeatList from './OnRepeatList'

const meta = {
  component: OnRepeatList,
  args: { songs: albumSongs.slice(0, 6), currentSongId: null, onPlay: fn(), onOpenArtist: fn(), onMore: fn() },
} satisfies Meta<typeof OnRepeatList>

export default meta
type Story = StoryObj<typeof meta>

/** Two columns on the desktop; the numbers run down the first, then the second */
export const TwoColumns: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByText('Morning Static'))
    await expect(args.onPlay).toHaveBeenCalledWith(4)
  },
}

export const Playing: Story = { args: { currentSongId: 'so-2' } }

export const Phone: Story = { globals: { viewport: { value: 'phone' } } }
