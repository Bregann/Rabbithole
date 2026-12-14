import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { song } from '../../.storybook/world/sampleData'
import { View } from 'react-native'
import { expect, fn } from 'storybook/test'
import QueueRow from './QueueRow'

const meta = {
  component: QueueRow,
  args: { song: song({ id: 'so-4', title: 'Quiet Engine' }), onPress: fn(), onRemove: fn(), onMore: fn() },
  decorators: [(Story) => <View style={{ width: 340 }}><Story /></View>],
  parameters: { world: { cache: { 'so-4': 'cached' } } },
} satisfies Meta<typeof QueueRow>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Remove Quiet Engine from the queue' }))
    await expect(args.onRemove).toHaveBeenCalledOnce()
    await expect(args.onPress).not.toHaveBeenCalled()
    await userEvent.click(canvas.getByText('Quiet Engine'))
    await expect(args.onPress).toHaveBeenCalledOnce()
  },
}

/** Up next on the phone player: smaller, and no remove button */
export const Compact: Story = { args: { compact: true, onRemove: undefined } }

export const Streaming: Story = { parameters: { world: { cache: {} } } }

export const LongTitle: Story = { args: { song: song({ id: 'so-4', title: 'Quiet Engine (Extended Version, Recorded Live at the Harbour Lights Festival)' }) } }
