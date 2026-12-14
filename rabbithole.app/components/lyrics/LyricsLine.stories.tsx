import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn } from 'storybook/test'
import LyricsLine from './LyricsLine'

const meta = {
  component: LyricsLine,
  args: { text: 'The harbour lights come on', state: 'upcoming', large: false, onPress: fn() },
} satisfies Meta<typeof LyricsLine>

export default meta
type Story = StoryObj<typeof meta>

/** Synced lines jump the song to where they start */
export const Upcoming: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'The harbour lights come on' }))
    await expect(args.onPress).toHaveBeenCalledOnce()
  },
}

export const Active: Story = { args: { state: 'active' } }

export const Past: Story = { args: { state: 'past' } }

export const Large: Story = { args: { state: 'active', large: true } }

/** A blank synced line is an instrumental break */
export const InstrumentalBreak: Story = { args: { text: '' } }

/** Plain lyrics can't be tapped */
export const Plain: Story = {
  args: { state: 'plain', onPress: undefined },
  play: async ({ canvas }) => {
    await expect(canvas.queryByRole('button')).toBeNull()
  },
}
