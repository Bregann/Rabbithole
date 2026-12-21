import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn, screen, userEvent, waitFor } from 'storybook/test'
import SpeedControl from './SpeedControl'

const meta = {
  component: SpeedControl,
  args: { speed: 1.1, onChange: fn() },
} satisfies Meta<typeof SpeedControl>

export default meta
type Story = StoryObj<typeof meta>

/** The button opens the speed picker, and Done closes it */
export const OpensThePicker: Story = {
  play: async ({ args, canvas }) => {
    await userEvent.click(canvas.getByRole('button', { name: /Change speed/ }))
    await userEvent.click(await screen.findByRole('button', { name: '1.5×' }))
    await expect(args.onChange).toHaveBeenCalledWith(1.5)
    await userEvent.click(screen.getByRole('button', { name: 'Done' }))
    await waitFor(() => expect(screen.queryByRole('button', { name: 'Done' })).toBeNull())
  },
}

export const Large: Story = { args: { large: true } }
