import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import CoverCollage from './CoverCollage'

const meta = {
  component: CoverCollage,
  args: { coverArtIds: ['al-1', 'al-2', 'al-3', 'al-4'], size: 160 },
} satisfies Meta<typeof CoverCollage>

export default meta
type Story = StoryObj<typeof meta>

export const Four: Story = {}

/** Fewer than four: the first fills the square */
export const Two: Story = { args: { coverArtIds: ['al-5', 'al-6'] } }

export const None: Story = { args: { coverArtIds: [] } }
