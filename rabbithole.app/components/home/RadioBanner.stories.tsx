import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn } from 'storybook/test'
import RadioBanner from './RadioBanner'

const meta = {
  component: RadioBanner,
  args: { onOpen: fn() },
} satisfies Meta<typeof RadioBanner>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('link', { name: /Rabbithole Radio/ }))
    await expect(args.onOpen).toHaveBeenCalledOnce()
  },
}

export const Phone: Story = { globals: { viewport: { value: 'phone' } } }
