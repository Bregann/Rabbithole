import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn } from 'storybook/test'
import MadeForYouShelf from './MadeForYouShelf'

const playlists = [
  { id: 'lb-1', name: 'Weekly Exploration', kind: 'weekly-exploration', description: null, createdAt: '2026-12-08T00:00:00Z' },
  { id: 'lb-2', name: 'Weekly Jams', kind: 'weekly-jams', description: null, createdAt: '2026-12-08T00:00:00Z' },
  { id: 'lb-3', name: 'Daily Jams', kind: 'daily-jams', description: null, createdAt: '2026-12-14T00:00:00Z' },
  { id: 'lb-4', name: 'Top Discoveries of 2025', kind: 'top-discoveries-of-2025', description: null, createdAt: '2026-01-01T00:00:00Z' },
]

const meta = {
  component: MadeForYouShelf,
  args: { playlists, onOpen: fn() },
} satisfies Meta<typeof MadeForYouShelf>

export default meta
type Story = StoryObj<typeof meta>

export const Grid: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(await canvas.findByRole('link', { name: /^Daily Jams/ }))
    await expect(args.onOpen).toHaveBeenCalledWith('lb-3')
  },
}

export const SingleRow: Story = { args: { singleRow: true } }

/** A shelf that scrolls sideways on a phone */
export const PhoneShelf: Story = { args: { tileWidth: 134 }, globals: { viewport: { value: 'phone' } } }
