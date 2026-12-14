import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import Button from '@/components/common/Button'
import { expect, fn } from 'storybook/test'
import CollectionHeader from './CollectionHeader'

const onOpenArtist = fn()
const onOpenGenre = fn()

const meta = {
  component: CollectionHeader,
  args: {
    kicker: 'ALBUM',
    title: 'Paper Moons',
    subtitle: 'The Lowlands',
    onSubtitlePress: onOpenArtist,
    meta: '8 SONGS · 30 MIN',
    links: [
      { key: 'genre-indie', label: 'Indie Pop', accessibilityLabel: 'Browse Indie Pop', onPress: onOpenGenre },
      { key: 'genre-dream', label: 'Dream Pop', accessibilityLabel: 'Browse Dream Pop', onPress: fn() },
      { key: 'year', label: '2024', accessibilityLabel: 'Browse albums from 2024', onPress: fn() },
    ],
    coverArtId: 'al-1',
    compact: false,
    children: (
      <>
        <Button label="Play" variant="primary" icon="play" onPress={() => {}} />
        <Button label="Shuffle" icon="shuffle" onPress={() => {}} />
      </>
    ),
  },
} satisfies Meta<typeof CollectionHeader>

export default meta
type Story = StoryObj<typeof meta>

export const Album: Story = {
  play: async ({ canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('link', { name: 'The Lowlands' }))
    await expect(onOpenArtist).toHaveBeenCalledOnce()
    await userEvent.click(canvas.getByRole('link', { name: 'Browse Indie Pop' }))
    await expect(onOpenGenre).toHaveBeenCalledOnce()
  },
}

export const Artist: Story = {
  args: { kicker: 'ARTIST', title: 'The Lowlands', subtitle: undefined, meta: '3 ALBUMS · 24 SONGS', links: [], coverArtId: 'ar-1', round: true, fallbackIcon: 'person' },
}

/** A playlist by someone else: the owner isn't a link */
export const Playlist: Story = {
  args: { kicker: 'PLAYLIST', title: 'Late Night Drives', subtitle: 'By eleanor', onSubtitlePress: undefined, links: undefined, coverArtId: 'pl-1', fallbackIcon: 'playlists' },
  play: async ({ canvas }) => {
    await expect(canvas.queryByRole('link')).toBeNull()
  },
}

/** No cover art anywhere */
export const NoCover: Story = { args: { coverArtId: null, fallbackIcon: 'disc' } }

export const LongTitle: Story = { args: { title: 'Songs for the Long Drive North, Recorded Live at the Harbour Lights Festival (Deluxe Edition)' } }

export const Phone: Story = { args: { compact: true }, globals: { viewport: { value: 'phone' } } }
