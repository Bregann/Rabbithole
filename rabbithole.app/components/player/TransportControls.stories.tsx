import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn } from 'storybook/test'
import TransportControls from './TransportControls'

const meta = {
  component: TransportControls,
  args: {
    size: 'large',
    isPlaying: true,
    isBuffering: false,
    shuffle: false,
    repeat: 'off',
    disabled: false,
    onTogglePlay: fn(),
    onNext: fn(),
    onPrevious: fn(),
    onToggleShuffle: fn(),
    onCycleRepeat: fn(),
    onSkipBack: fn(),
    onSkipForward: fn(),
  },
} satisfies Meta<typeof TransportControls>

export default meta
type Story = StoryObj<typeof meta>

export const Playing: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Pause' }))
    await userEvent.click(canvas.getByRole('button', { name: 'Next' }))
    await expect(args.onTogglePlay).toHaveBeenCalledOnce()
    await expect(args.onNext).toHaveBeenCalledOnce()
  },
}

export const Paused: Story = { args: { isPlaying: false } }

export const Buffering: Story = { args: { isBuffering: true } }

export const ShuffleAndRepeatOne: Story = { args: { shuffle: true, repeat: 'one' } }

/** The player bar on desktop */
export const BarSize: Story = { args: { size: 'bar' } }

/** Nothing in the queue */
export const Disabled: Story = { args: { isPlaying: false, disabled: true } }

/** Podcasts and audiobooks: skip back and forward take the places of shuffle and repeat */
export const SpokenWord: Story = {
  args: { spokenWord: true },
  play: async ({ args, canvas, userEvent }) => {
    await expect(canvas.queryByRole('button', { name: /^Shuffle/ })).toBeNull()
    await userEvent.click(canvas.getByRole('button', { name: /^Forward/ }))
    await expect(args.onSkipForward).toHaveBeenCalledOnce()
  },
}

/** A station: it plays in its own order, so Stop takes shuffle's place */
export const Station: Story = {
  args: { station: true, onStop: fn() },
  play: async ({ args, canvas, userEvent }) => {
    await expect(canvas.queryByRole('button', { name: /Shuffle/ })).toBeNull()
    await expect(canvas.getByRole('button', { name: 'Next' })).not.toHaveAttribute('aria-disabled', 'true')
    await userEvent.click(canvas.getByRole('button', { name: 'Stop the station' }))
    await expect(args.onStop).toHaveBeenCalled()
  },
}
