import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { albumSongs } from '../../.storybook/world/sampleData'
import { View } from 'react-native'
import { expect, fn } from 'storybook/test'
import QueuePanel from './QueuePanel'

const meta = {
  component: QueuePanel,
  args: {
    currentSong: albumSongs[0],
    upcoming: albumSongs.slice(1),
    upcomingStart: 1,
    onPlayAt: fn(),
    onRemoveAt: fn(),
    onClear: fn(),
    onClose: fn(),
  },
  decorators: [(Story) => <View style={{ height: 640, flexDirection: 'row', justifyContent: 'flex-end' }}><Story /></View>],
} satisfies Meta<typeof QueuePanel>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Close queue' }))
    await expect(args.onClose).toHaveBeenCalledOnce()
  },
}

export const Empty: Story = { args: { currentSong: null, upcoming: [], upcomingStart: 0 } }
