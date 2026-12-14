import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import NowPlayingArtwork from './NowPlayingArtwork'
import { expect, fn } from 'storybook/test'
import PlayerSwipeArea from './PlayerSwipeArea'

const meta = {
  component: PlayerSwipeArea,
  args: { onNext: fn(), onPrevious: fn(), children: <NowPlayingArtwork coverArtId="al-1" size={260} /> },
} satisfies Meta<typeof PlayerSwipeArea>

export default meta
type Story = StoryObj<typeof meta>

/** Swipe the cover sideways to skip; the page still scrolls up and down */
export const Sideways: Story = {
  play: async ({ args }) => {
    await expect(args.onNext).not.toHaveBeenCalled()
  },
}

/** The mini player's: up opens the player too */
export const WithSwipeUp: Story = { args: { onSwipeUp: fn() } }

/** Now playing's: down closes it */
export const WithSwipeDown: Story = { args: { onSwipeDown: fn() } }
