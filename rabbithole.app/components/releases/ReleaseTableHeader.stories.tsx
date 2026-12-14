import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { releases } from '../../.storybook/world/sampleData'
import { View } from 'react-native'
import { fn } from 'storybook/test'
import ReleaseRow from './ReleaseRow'
import ReleaseTableHeader from './ReleaseTableHeader'

const meta = {
  component: ReleaseTableHeader,
  decorators: [(Story) => <View style={{ padding: 24 }}><Story /></View>],
} satisfies Meta<typeof ReleaseTableHeader>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {}

/** Over the rows, so the columns can be checked to line up */
export const WithRows: Story = {
  render: () => (
    <View>
      <ReleaseTableHeader />
      {releases.map((item) => <ReleaseRow key={item.guid} release={item} expectedTrackCount={10} grabbing={false} disabled={false} onGrab={fn()} />)}
    </View>
  ),
}
