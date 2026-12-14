import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { Text, View } from 'react-native'
import { expect, fn } from 'storybook/test'
import SheetSwipeArea from './SheetSwipeArea'

const meta = {
  component: SheetSwipeArea,
  args: {
    onSwipeDown: fn(),
    children: (
      <View style={{ height: 320, alignItems: 'center', justifyContent: 'center' }}>
        <Text style={{ color: 'gray' }}>Swipe down to close</Text>
      </View>
    ),
  },
} satisfies Meta<typeof SheetSwipeArea>

export default meta
type Story = StoryObj<typeof meta>

export const SwipeDown: Story = {
  play: async ({ args, canvas }) => {
    await expect(canvas.getByText('Swipe down to close')).toBeVisible()
    await expect(args.onSwipeDown).not.toHaveBeenCalled()
  },
}

/** Up opens the queue on now playing */
export const SwipeUpToo: Story = { args: { onSwipeUp: fn() } }

/** Off while the queue sheet on top handles its own swipes */
export const Disabled: Story = { args: { enabled: false } }
