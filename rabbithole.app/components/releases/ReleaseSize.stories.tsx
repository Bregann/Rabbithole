import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { release } from '../../.storybook/world/sampleData'
import { View } from 'react-native'
import { expect } from 'storybook/test'
import ReleaseSize from './ReleaseSize'

const meta = {
  component: ReleaseSize,
  args: { release: release() },
  decorators: [(Story) => <View style={{ padding: 24, gap: 4 }}><Story /></View>],
} satisfies Meta<typeof ReleaseSize>

export default meta
type Story = StoryObj<typeof meta>

export const Expected: Story = {}

/** Too small for its format: likely a transcode */
export const SuspiciouslySmall: Story = {
  args: { release: release({ sizeBytes: 60_000_000, kbps: 140, sizeVerdict: 'SuspiciouslySmall' }) },
  play: async ({ canvas }) => {
    await expect(canvas.getByText('SMALL FOR ITS FORMAT')).toBeVisible()
  },
}

export const SuspiciouslyLarge: Story = { args: { release: release({ sizeBytes: 2_400_000_000, sizeVerdict: 'SuspiciouslyLarge' }) } }

export const NoBitrate: Story = { args: { release: release({ kbps: null, sizeVerdict: 'Unknown' }) } }
