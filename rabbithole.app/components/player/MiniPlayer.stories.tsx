import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { episode, hostClip, song } from '../../.storybook/world/sampleData'
import { View } from 'react-native'
import { expect, fn } from 'storybook/test'
import MiniPlayer from './MiniPlayer'

const meta = {
  component: MiniPlayer,
  args: {
    song: song(),
    isPlaying: true,
    bottom: 16,
    onOpen: fn(),
    onTogglePlay: fn(),
    onToggleFavourite: fn(),
    onSkipBack: fn(),
    onNext: fn(),
    onPrevious: fn(),
  },
  globals: { viewport: { value: 'phone' } },
  decorators: [(Story) => <View style={{ flex: 1 }}><Story /></View>],
  parameters: { world: { progress: { position: 74, duration: 222 } } },
} satisfies Meta<typeof MiniPlayer>

export default meta
type Story = StoryObj<typeof meta>

export const Playing: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Pause' }))
    await expect(args.onTogglePlay).toHaveBeenCalledOnce()
    await userEvent.click(canvas.getByRole('button', { name: /Harbour Lights/ }))
    await expect(args.onOpen).toHaveBeenCalledOnce()
  },
}

export const Paused: Story = { args: { isPlaying: false } }

export const Favourite: Story = { args: { song: song({ isFavourite: true }) } }

/** An episode: 15 seconds back instead of the heart */
export const Episode: Story = {
  args: { song: episode() },
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Back 15 seconds' }))
    await expect(args.onSkipBack).toHaveBeenCalledOnce()
  },
}

/** A station host's break: no heart, as it isn't a library song */
export const HostClip: Story = {
  args: { song: hostClip() },
  play: async ({ canvas }) => {
    await expect(canvas.queryByRole('button', { name: 'Favourite' })).toBeNull()
    await expect(canvas.queryByRole('button', { name: /Back 15 seconds/ })).toBeNull()
  },
}

export const LongTitle: Story = { args: { song: song({ title: 'Quiet Engine (Extended Version, Recorded Live at the Harbour Lights Festival)' }) } }
