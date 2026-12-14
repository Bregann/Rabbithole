import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn } from 'storybook/test'
import SpeedButton from './SpeedButton'

const meta = {
  component: SpeedButton,
  args: { speed: 1, onPress: fn() },
} satisfies Meta<typeof SpeedButton>

export default meta
type Story = StoryObj<typeof meta>

export const Normal: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: /Change speed/ }))
    await expect(args.onPress).toHaveBeenCalledOnce()
  },
}

/** Picked out when it isn't the normal speed */
export const Faster: Story = { args: { speed: 1.5 } }

export const Large: Story = { args: { speed: 1.25, large: true } }
