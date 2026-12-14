import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn } from 'storybook/test'
import WrapUpSongRow from './WrapUpSongRow'

const meta = {
  component: WrapUpSongRow,
  args: { rank: 1, title: 'Harbour Lights', artistName: 'The Lowlands', meta: '142 PLAYS', coverArtId: 'al-1', inLibrary: true, isPlaying: false, onPress: fn() },
} satisfies Meta<typeof WrapUpSongRow>

export default meta
type Story = StoryObj<typeof meta>

/** Number one gets the accent */
export const TopSong: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: /Harbour Lights/ }))
    await expect(args.onPress).toHaveBeenCalledOnce()
  },
}

export const FurtherDown: Story = { args: { rank: 37, meta: '21 PLAYS' } }

export const Playing: Story = { args: { isPlaying: true } }

/** Listened to elsewhere (from ListenBrainz) but not in the library: it can't be played */
export const NotInLibrary: Story = {
  args: { rank: 4, coverArtId: null, inLibrary: false },
  play: async ({ canvas }) => {
    await expect(canvas.queryByRole('button')).toBeNull()
    await expect(canvas.getByText(/NOT IN YOUR LIBRARY/)).toBeVisible()
  },
}

export const LongNames: Story = {
  args: { title: 'The Night Bus Home (Live at the Lifeboat Station, Extended Version)', artistName: 'Marlow Pike and the Harbour Wall Orchestra' },
}

export const Phone: Story = { globals: { viewport: { value: 'phone' } } }
