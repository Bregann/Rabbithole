import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { albumSongs, episode, hostClip } from '../../.storybook/world/sampleData'
import { worldActions } from '../../.storybook/world/world'
import { View } from 'react-native'
import { expect, fn } from 'storybook/test'
import PlayerBar from './PlayerBar'

const meta = {
  component: PlayerBar,
  args: { queueOpen: true, onToggleQueue: fn() },
  decorators: [(Story) => <View style={{ flex: 1, justifyContent: 'flex-end', margin: -24 }}><Story /></View>],
  parameters: {
    world: { player: { queue: albumSongs, index: 0, isPlaying: true }, progress: { position: 74, duration: 222 }, cache: { 'so-1': 'cached' } },
  },
} satisfies Meta<typeof PlayerBar>

export default meta
type Story = StoryObj<typeof meta>

export const Playing: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Pause' }))
    await expect(worldActions.player.togglePlay).toHaveBeenCalledOnce()
    await userEvent.click(canvas.getByRole('button', { name: 'Show lyrics' }))
    await expect(worldActions.router.push).toHaveBeenCalledWith({ pathname: '/now-playing', params: { view: 'lyrics' } })
    await userEvent.click(canvas.getByRole('button', { name: 'Hide queue' }))
    await expect(args.onToggleQueue).toHaveBeenCalledOnce()
  },
}

/** On now playing with the lyrics open, the button hides them */
export const LyricsOpen: Story = {
  parameters: { world: { route: { pathname: '/now-playing', params: { view: 'lyrics' } } } },
  play: async ({ canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Hide lyrics' }))
    await expect(worldActions.router.setParams).toHaveBeenCalledWith({ view: undefined })
  },
}

export const Paused: Story = { parameters: { world: { player: { queue: albumSongs, index: 3, isPlaying: false } } } }

export const Buffering: Story = { parameters: { world: { player: { queue: albumSongs, index: 0, isPlaying: true, isBuffering: true } } } }

export const ShuffleAndRepeat: Story = { parameters: { world: { player: { queue: albumSongs, index: 2, isPlaying: true, shuffle: true, repeat: 'all' } } } }

/** An episode: skips, speed, and no lyrics */
export const Episode: Story = {
  parameters: { world: { player: { queue: [episode()], index: 0, isPlaying: true }, progress: { position: 610, duration: 2_520 } } },
  play: async ({ canvas }) => {
    await expect(canvas.queryByRole('button', { name: 'Show lyrics' })).toBeNull()
    await expect(canvas.getByRole('button', { name: /Change speed/ })).toBeVisible()
  },
}

/** A station host's break: no lyrics and no heart */
export const HostClip: Story = {
  parameters: { world: { player: { queue: [hostClip()], index: 0, isPlaying: true, source: { kind: 'station', id: 'Library:', name: 'Rabbithole Radio' } }, progress: { position: 3, duration: 9 } } },
  play: async ({ canvas }) => {
    await expect(canvas.queryByRole('button', { name: 'Show lyrics' })).toBeNull()
    await expect(canvas.queryByRole('button', { name: 'Favourite' })).toBeNull()
  },
}

export const NothingPlaying: Story = { parameters: { world: { player: { queue: [], index: -1, isPlaying: false } } } }

export const QueueHidden: Story = { args: { queueOpen: false } }
