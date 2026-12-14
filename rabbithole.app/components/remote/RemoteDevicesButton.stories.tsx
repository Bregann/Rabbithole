import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn } from 'storybook/test'
import RemoteDevicesButton from './RemoteDevicesButton'

const meta = {
  component: RemoteDevicesButton,
  args: { active: false, onPress: fn() },
} satisfies Meta<typeof RemoteDevicesButton>

export default meta
type Story = StoryObj<typeof meta>

export const Idle: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Your devices' }))
    await expect(args.onPress).toHaveBeenCalledOnce()
  },
}

export const Controlling: Story = { args: { active: true } }
