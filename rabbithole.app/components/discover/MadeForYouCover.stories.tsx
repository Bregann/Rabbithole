import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { View } from 'react-native'
import MadeForYouCover from './MadeForYouCover'

const meta = {
  component: MadeForYouCover,
  args: { label: 'EXPLORE', variant: 0, size: 180 },
} satisfies Meta<typeof MadeForYouCover>

export default meta
type Story = StoryObj<typeof meta>

export const Exploration: Story = {}

export const Jams: Story = { args: { label: 'JAMS', variant: 1 } }

export const Daily: Story = { args: { label: 'DAILY', variant: 2 } }

export const TopOfTheYear: Story = { args: { label: '2025', variant: 3 } }

/** With no size it fills its parent's width */
export const FillsWidth: Story = {
  args: { size: undefined },
  decorators: [(Story) => <View style={{ width: 260 }}><Story /></View>],
}
