import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn } from 'storybook/test'
import StationHero from './StationHero'

const meta = {
  component: StationHero,
  args: { onAir: false, tuning: false, compact: false, onTuneIn: fn() },
} satisfies Meta<typeof StationHero>

export default meta
type Story = StoryObj<typeof meta>

export const Desktop: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Tune in' }))
    await expect(args.onTuneIn).toHaveBeenCalledOnce()
  },
}

/** Rabbithole Radio is playing: tuning in again starts a fresh batch */
export const OnAir: Story = {
  args: { onAir: true },
  play: async ({ canvas }) => {
    await expect(canvas.getByText('ON AIR')).toBeVisible()
    await expect(canvas.getByRole('button', { name: 'Tune in again' })).toBeVisible()
  },
}

export const Tuning: Story = { args: { tuning: true } }

export const Phone: Story = { args: { compact: true }, globals: { viewport: { value: 'phone' } } }
