import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { albumSongs } from '../../.storybook/world/sampleData'
import { View } from 'react-native'
import { expect, fn, waitFor } from 'storybook/test'
import QueueSheet from './QueueSheet'

const meta = {
  component: QueueSheet,
  args: {
    currentSong: albumSongs[0],
    upcoming: albumSongs.slice(1),
    upcomingStart: 1,
    onPlayAt: fn(),
    onRemoveAt: fn(),
    onClear: fn(),
    onClose: fn(),
  },
  globals: { viewport: { value: 'phone' } },
  decorators: [(Story) => <View style={{ flex: 1, margin: -24 }}><Story /></View>],
} satisfies Meta<typeof QueueSheet>

export default meta
type Story = StoryObj<typeof meta>

/** Waits for the sheet to spring up from below the window */
const settled = async (canvasElement: HTMLElement) => {
  await waitFor(() => expect(canvasElement.querySelector('[aria-label="Queue"]')?.getBoundingClientRect().top).toBeLessThan(120), { timeout: 3000 })
}

export const Open: Story = {
  play: async ({ canvasElement }) => {
    await settled(canvasElement)
  },
}

export const NothingNext: Story = {
  args: { currentSong: albumSongs[7], upcoming: [], upcomingStart: 8 },
  play: async ({ canvasElement }) => {
    await settled(canvasElement)
  },
}

/** It slides away before it says it's closed */
export const Closing: Story = {
  // By the end it has slid off the page, where there's nothing to check
  parameters: { a11y: { test: 'off' } },
  play: async ({ args, canvas, canvasElement, userEvent }) => {
    await settled(canvasElement)
    await userEvent.click(canvas.getByRole('button', { name: 'Close queue' }))
    await waitFor(() => expect(args.onClose).toHaveBeenCalledOnce())
  },
}
