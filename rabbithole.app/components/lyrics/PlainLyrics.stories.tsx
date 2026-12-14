import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { plainLyrics } from '../../.storybook/world/sampleData'
import { View } from 'react-native'
import { expect } from 'storybook/test'
import PlainLyrics from './PlainLyrics'

const meta = {
  component: PlainLyrics,
  args: { lines: plainLyrics, sourceLabel: 'LYRICS FROM NAVIDROME', large: false },
  decorators: [(Story) => <View style={{ height: 420, width: 420 }}><Story /></View>],
} satisfies Meta<typeof PlainLyrics>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {
  play: async ({ canvas }) => {
    await expect(canvas.getByText('NOT SYNCED · LYRICS FROM NAVIDROME')).toBeInTheDocument()
  },
}

export const Large: Story = { args: { large: true, sourceLabel: 'LYRICS FROM LRCLIB' } }
