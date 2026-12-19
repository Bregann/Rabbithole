import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { View } from 'react-native'
import { expect, fn } from 'storybook/test'
import StationTile from './StationTile'

const meta = {
  component: StationTile,
  args: { name: 'Indie Pop Radio', detail: '1,240 SONGS', onAir: false, tuning: false, onPress: fn() },
  decorators: [(Story) => <View style={{ width: 180 }}><Story /></View>],
} satisfies Meta<typeof StationTile>

export default meta
type Story = StoryObj<typeof meta>

/** A genre: no cover, so a radio icon */
export const Genre: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: /Indie Pop Radio/ }))
    await expect(args.onPress).toHaveBeenCalledOnce()
    await expect(canvas.queryByText('ON AIR')).toBeNull()
  },
}

/** A decade or playlist shows its cover */
export const WithCover: Story = { args: { name: '90s Radio', detail: '84 ALBUMS', coverArtId: 'al-1' } }

/** The station playing now */
export const OnAir: Story = {
  args: { name: '90s Radio', detail: '84 ALBUMS', coverArtId: 'al-1', onAir: true },
  play: async ({ canvas }) => {
    await expect(canvas.getByText('ON AIR')).toBeVisible()
  },
}

/** Waiting for the first batch: it can't be pressed again */
export const Tuning: Story = {
  args: { tuning: true },
  play: async ({ canvas }) => {
    const tile = canvas.getByRole('button', { name: /Indie Pop Radio/ })
    await expect(tile).toHaveAttribute('aria-busy', 'true')
    await expect(tile).toHaveAttribute('aria-disabled', 'true')
  },
}

/** Long names wrap onto two lines */
export const LongName: Story = { args: { name: 'Progressive Electronic Ambient Post-Rock Radio', detail: '38 SONGS' } }
