import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { albumSongs, episode } from '../../.storybook/world/sampleData'
import { worldActions } from '../../.storybook/world/world'
import { View } from 'react-native'
import { expect, fn } from 'storybook/test'
import QueueContent from './QueueContent'

const meta = {
  component: QueueContent,
  args: {
    currentSong: albumSongs[1],
    upcoming: albumSongs.slice(2),
    upcomingStart: 2,
    onPlayAt: fn(),
    onRemoveAt: fn(),
    onClear: fn(),
  },
  decorators: [(Story) => <View style={{ width: 360, gap: 24 }}><Story /></View>],
  parameters: { world: { cache: { 'so-3': 'cached', 'so-4': 0.4 } } },
} satisfies Meta<typeof QueueContent>

export default meta
type Story = StoryObj<typeof meta>

/** Removing and playing use the song's place in the whole queue */
export const Default: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Remove Low Tide from the queue' }))
    await expect(args.onRemoveAt).toHaveBeenCalledWith(6)
    await userEvent.click(canvas.getByText('Lanterns'))
    await expect(args.onPlayAt).toHaveBeenCalledWith(5)
    await userEvent.pointer({ keys: '[MouseRight]', target: canvas.getByText('Driftwood') })
    await expect(worldActions.songActions.openSongActions).toHaveBeenCalledWith(expect.objectContaining({ queueIndex: 2 }))
    await userEvent.click(canvas.getByRole('button', { name: 'Clear' }))
    await expect(args.onClear).toHaveBeenCalledOnce()
  },
}

/** The last song: nothing after it */
export const LastSong: Story = { args: { currentSong: albumSongs[7], upcoming: [], upcomingStart: 8 } }

export const NothingPlaying: Story = { args: { currentSong: null, upcoming: [], upcomingStart: 0 } }

export const Episode: Story = { args: { currentSong: episode(), upcoming: [], upcomingStart: 1 } }
