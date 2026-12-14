import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn } from 'storybook/test'
import CastButton from './CastButton'

const meta = {
  component: CastButton,
  args: { active: false, onPress: fn() },
} satisfies Meta<typeof CastButton>

export default meta
type Story = StoryObj<typeof meta>

export const Idle: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Play on a speaker or TV' }))
    await expect(args.onPress).toHaveBeenCalledOnce()
  },
}

/** Accent coloured while connecting to or playing on a device */
export const Casting: Story = {
  args: { active: true },
  play: async ({ canvas }) => {
    await expect(canvas.getByRole('button', { name: 'Playing on another device' })).toBeVisible()
  },
}
