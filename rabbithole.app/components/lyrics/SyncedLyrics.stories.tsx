import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { syncedLyrics } from '../../.storybook/world/sampleData'
import { View } from 'react-native'
import { expect, fn } from 'storybook/test'
import SyncedLyrics from './SyncedLyrics'

const meta = {
  component: SyncedLyrics,
  args: { lines: syncedLyrics, sourceLabel: 'LYRICS FROM LRCLIB', height: 420, large: false, onSeek: fn() },
  decorators: [(Story) => <View style={{ height: 420, width: 420 }}><Story /></View>],
  parameters: { world: { progress: { position: 30, duration: 222 } } },
} satisfies Meta<typeof SyncedLyrics>

export default meta
type Story = StoryObj<typeof meta>

/** Part way through: earlier lines are dimmed, the current one lit */
export const Following: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'I kept a lantern by the door' }))
    await expect(args.onSeek).toHaveBeenCalledWith(33)
  },
}

/** Before the first line, nothing is lit yet */
export const BeforeTheWords: Story = { parameters: { world: { progress: { position: 4, duration: 222 } } } }

export const NearTheEnd: Story = { parameters: { world: { progress: { position: 66, duration: 222 } } } }

export const Large: Story = { args: { large: true } }
