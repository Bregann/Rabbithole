import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn } from 'storybook/test'
import AccountBadge from './AccountBadge'

const meta = {
  component: AccountBadge,
  args: { username: 'ben', onPress: fn() },
} satisfies Meta<typeof AccountBadge>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Account and settings for ben' }))
    await expect(args.onPress).toHaveBeenCalledOnce()
  },
}

export const Small: Story = { args: { username: 'eleanor', size: 32 } }
