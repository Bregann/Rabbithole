import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn } from 'storybook/test'
import WrapUpBanner from './WrapUpBanner'

const meta = {
  component: WrapUpBanner,
  args: { year: 2026, isFinished: false, onOpen: fn() },
} satisfies Meta<typeof WrapUpBanner>

export default meta
type Story = StoryObj<typeof meta>

/** December: the year is still going */
export const SoFar: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('link', { name: /Your 2026 so far/ }))
    await expect(args.onOpen).toHaveBeenCalledOnce()
  },
}

/** January: last year's is finished */
export const Finished: Story = { args: { year: 2025, isFinished: true } }

export const Phone: Story = { globals: { viewport: { value: 'phone' } } }
