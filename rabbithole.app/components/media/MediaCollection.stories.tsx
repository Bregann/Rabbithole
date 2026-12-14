import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { albums } from '../../.storybook/world/sampleData'
import { expect } from 'storybook/test'
import MediaCollection, { SHELF_TILE_WIDTH } from './MediaCollection'
import MediaTile from './MediaTile'

const tiles = (width?: number) => albums.map((album) => (
  <MediaTile key={album.id} title={album.name} subtitle={album.artistName} coverArtId={album.coverArtId} width={width} onPress={() => {}} />
))

const meta = {
  component: MediaCollection,
  args: { children: tiles() },
} satisfies Meta<typeof MediaCollection>

export default meta
type Story = StoryObj<typeof meta>

/** As many columns as fit, stretched to fill the row */
export const Grid: Story = {}

/** Only what fits on one row */
export const SingleRow: Story = {
  args: { singleRow: true, children: [...tiles(), ...tiles().map((tile) => ({ ...tile, key: `again-${tile.key}` }))] },
  play: async ({ canvas }) => {
    await expect((await canvas.findAllByRole('link')).length).toBeLessThan(12)
  },
}

/** A phone grid: two columns */
export const PhoneGrid: Story = { globals: { viewport: { value: 'phone' } } }

/** A phone shelf scrolls sideways */
export const PhoneShelf: Story = {
  args: { shelfOnPhone: true, children: tiles(SHELF_TILE_WIDTH) },
  globals: { viewport: { value: 'phone' } },
}
