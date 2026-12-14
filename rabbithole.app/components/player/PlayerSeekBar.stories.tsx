import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { song } from '../../.storybook/world/sampleData'
import { View } from 'react-native'
import { expect } from 'storybook/test'
import PlayerSeekBar from './PlayerSeekBar'

const meta = {
  component: PlayerSeekBar,
  args: { variant: 'bar' },
  decorators: [(Story) => <View style={{ width: 480 }}><Story /></View>],
  parameters: { world: { player: { queue: [song()], index: 0 }, progress: { position: 74, duration: 222 } } },
} satisfies Meta<typeof PlayerSeekBar>

export default meta
type Story = StoryObj<typeof meta>

/** The desktop bar: times either side */
export const Bar: Story = {
  play: async ({ canvas }) => {
    await expect(canvas.getByRole('slider', { name: 'Seek' })).toHaveAttribute('aria-valuenow', '33')
    await expect(canvas.getByText('1:14')).toBeVisible()
    await expect(canvas.getByText('3:42')).toBeVisible()
  },
}

/** Now playing: times and quality underneath */
export const Large: Story = { args: { variant: 'large', qualityLabel: 'FLAC · LOSSLESS' } }

/** Part of the song saved on this device, shown behind the fill */
export const Caching: Story = { parameters: { world: { cache: { 'so-1': 0.6 } } } }

export const Cached: Story = { parameters: { world: { cache: { 'so-1': 'cached' } } } }

/** Before the length arrives it comes from the song */
export const LengthFromSong: Story = { parameters: { world: { progress: { position: 0, duration: 0 } } } }
