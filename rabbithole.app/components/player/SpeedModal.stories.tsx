import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn, screen, userEvent } from 'storybook/test'
import SpeedModal from './SpeedModal'

const meta = {
  component: SpeedModal,
  args: { speed: 1, onChange: fn(), onClose: fn() },
} satisfies Meta<typeof SpeedModal>

export default meta
type Story = StoryObj<typeof meta>

/** A common speed is one tap; the one in use is picked out */
export const Normal: Story = {
  play: async ({ args }) => {
    await expect(await screen.findByRole('button', { name: '1×' })).toHaveAttribute('aria-pressed', 'true')
    await userEvent.click(screen.getByRole('button', { name: '1.1×' }))
    await expect(args.onChange).toHaveBeenCalledWith(1.1)
  },
}

/** − and + move by 0.05 */
export const Nudge: Story = {
  args: { speed: 1.1 },
  play: async ({ args }) => {
    await userEvent.click(await screen.findByRole('button', { name: 'Faster' }))
    await expect(args.onChange).toHaveBeenLastCalledWith(1.15)
    await userEvent.click(screen.getByRole('button', { name: 'Slower' }))
    await expect(args.onChange).toHaveBeenLastCalledWith(1.05)
  },
}

/** Any speed in range can be typed */
export const TypeASpeed: Story = {
  play: async ({ args }) => {
    const field = await screen.findByLabelText('Any speed')
    await userEvent.type(field, '1,15')
    await userEvent.click(screen.getByRole('button', { name: 'Set' }))
    await expect(args.onChange).toHaveBeenCalledWith(1.15)
    await expect(field).toHaveValue('')
  },
}

/** A speed out of range isn't set, and says why */
export const TooFast: Story = {
  play: async ({ args }) => {
    await userEvent.type(await screen.findByLabelText('Any speed'), '3')
    await expect(screen.getByRole('button', { name: 'Set' })).toHaveAttribute('aria-disabled', 'true')
    await expect(screen.getByText('Enter a speed from 0.5 to 2')).toBeVisible()
    await expect(args.onChange).not.toHaveBeenCalled()
  },
}

/** At the top, + is off */
export const Fastest: Story = {
  args: { speed: 2 },
  play: async () => {
    await expect(await screen.findByRole('button', { name: 'Faster' })).toHaveAttribute('aria-disabled', 'true')
  },
}

/** A typed speed that isn't one of the common ones */
export const InBetween: Story = { args: { speed: 1.35 } }

export const Phone: Story = { args: { speed: 1.25 }, globals: { viewport: { value: 'phone' } } }
