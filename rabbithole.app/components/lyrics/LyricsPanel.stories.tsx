import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { plainLyrics, syncedLyrics } from '../../.storybook/world/sampleData'
import { expect, fn } from 'storybook/test'
import LyricsPanel from './LyricsPanel'

const meta = {
  component: LyricsPanel,
  args: {
    lyrics: { source: 'Lrclib', synced: true, instrumental: false, lines: syncedLyrics },
    isError: false,
    height: 420,
    large: false,
    onRetry: fn(),
    onSeek: fn(),
  },
  parameters: { world: { progress: { position: 30, duration: 222 } } },
} satisfies Meta<typeof LyricsPanel>

export default meta
type Story = StoryObj<typeof meta>

export const Synced: Story = {}

export const Plain: Story = { args: { lyrics: { source: 'Navidrome', synced: false, instrumental: false, lines: plainLyrics } } }

export const Loading: Story = { args: { lyrics: undefined } }

export const Failed: Story = {
  args: { isError: true },
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Try again' }))
    await expect(args.onRetry).toHaveBeenCalledOnce()
  },
}

export const Instrumental: Story = { args: { lyrics: { source: 'Lrclib', synced: false, instrumental: true, lines: [] } } }

export const NoLyrics: Story = { args: { lyrics: { source: 'None', synced: false, instrumental: false, lines: [] } } }
