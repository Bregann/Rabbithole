import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { release } from '../../.storybook/world/sampleData'
import { View } from 'react-native'
import ReleaseTracks from './ReleaseTracks'

const meta = {
  component: ReleaseTracks,
  args: { release: release(), expectedTrackCount: 10 },
  decorators: [(Story) => <View style={{ padding: 24 }}><Story /></View>],
} satisfies Meta<typeof ReleaseTracks>

export default meta
type Story = StoryObj<typeof meta>

/** Green: the same count as the album */
export const Matches: Story = {}

/** Amber: some tracks missing, or extras */
export const Different: Story = { args: { release: release({ trackCount: 8 }) } }

export const ReleaseDoesNotSay: Story = { args: { release: release({ trackCount: null }) } }

export const AlbumLengthUnknown: Story = { args: { expectedTrackCount: null } }
