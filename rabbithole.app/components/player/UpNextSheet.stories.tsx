import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { albumSongs } from '../../.storybook/world/sampleData'
import { View } from 'react-native'
import { expect, fn } from 'storybook/test'
import UpNextSheet from './UpNextSheet'

const meta = {
  component: UpNextSheet,
  args: { upcoming: albumSongs.slice(3), upcomingStart: 3, onOpenQueue: fn(), onPlayAt: fn() },
  globals: { viewport: { value: 'phone' } },
  decorators: [(Story) => <View style={{ flex: 1, justifyContent: 'flex-end' }}><Story /></View>],
} satisfies Meta<typeof UpNextSheet>

export default meta
type Story = StoryObj<typeof meta>

/** The next two songs; the rest are a swipe away */
export const Default: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await expect(canvas.queryByText('Lanterns')).toBeNull()
    await userEvent.click(canvas.getByText('Morning Static'))
    await expect(args.onPlayAt).toHaveBeenCalledWith(4)
    await userEvent.click(canvas.getByRole('button', { name: 'UP NEXT · SWIPE UP FOR QUEUE' }))
    await expect(args.onOpenQueue).toHaveBeenCalledOnce()
  },
}

export const NothingNext: Story = { args: { upcoming: [], upcomingStart: 8 } }
