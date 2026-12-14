import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { episode, song } from '../../.storybook/world/sampleData'
import { View } from 'react-native'
import { expect, fn } from 'storybook/test'
import NowPlayingInfo from './NowPlayingInfo'

const meta = {
  component: NowPlayingInfo,
  args: { song: song(), onOpenNowPlaying: fn(), onOpenArtist: fn(), onToggleFavourite: fn(), onMore: fn() },
  decorators: [(Story) => <View style={{ width: 320 }}><Story /></View>],
} satisfies Meta<typeof NowPlayingInfo>

export default meta
type Story = StoryObj<typeof meta>

export const Song: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('link', { name: 'The Lowlands' }))
    await expect(args.onOpenArtist).toHaveBeenCalledOnce()
    await userEvent.click(canvas.getByRole('button', { name: 'Favourite' }))
    await expect(args.onToggleFavourite).toHaveBeenCalledOnce()
    await userEvent.pointer({ keys: '[MouseRight]', target: canvas.getByRole('link', { name: 'Harbour Lights' }) })
    await expect(args.onMore).toHaveBeenCalledOnce()
  },
}

export const Favourite: Story = { args: { song: song({ isFavourite: true }) } }

/** Episodes can't be favourited */
export const Episode: Story = {
  args: { song: episode() },
  play: async ({ canvas }) => {
    await expect(canvas.queryByRole('button', { name: 'Favourite' })).toBeNull()
  },
}

export const NothingPlaying: Story = { args: { song: null } }
