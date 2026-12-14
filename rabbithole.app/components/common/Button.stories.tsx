import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn } from 'storybook/test'
import Button from './Button'

const meta = {
  component: Button,
  args: { label: 'Download', icon: 'download', onPress: fn() },
} satisfies Meta<typeof Button>

export default meta
type Story = StoryObj<typeof meta>

export const Primary: Story = {
  args: { variant: 'primary' },
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Download' }))
    await expect(args.onPress).toHaveBeenCalledOnce()
  },
}

export const Outline: Story = { args: { variant: 'outline' } }

export const Large: Story = { args: { variant: 'primary', size: 'large', label: 'Shuffle library', icon: 'shuffle' } }

export const Loading: Story = { args: { variant: 'primary', loading: true } }

export const Disabled: Story = {
  args: { variant: 'primary', disabled: true },
  play: async ({ args, canvas }) => {
    await expect(canvas.getByRole('button', { name: 'Download' })).toHaveAttribute('aria-disabled', 'true')
    await expect(args.onPress).not.toHaveBeenCalled()
  },
}
