import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { View } from 'react-native'
import WrapUpMoment from './WrapUpMoment'

const meta = {
  component: WrapUpMoment,
  args: { label: 'BIGGEST DAY', value: 'Saturday 14 March', detail: '6 hours 12 minutes across 94 songs' },
  decorators: [(Story) => <View style={{ padding: 24, maxWidth: 360 }}><Story /></View>],
} satisfies Meta<typeof WrapUpMoment>

export default meta
type Story = StoryObj<typeof meta>

export const BiggestDay: Story = {}

export const LongestStreak: Story = { args: { label: 'LONGEST STREAK', value: '41 days in a row', detail: '2 Feb to 14 Mar' } }

/** A long song title wraps */
export const FirstSong: Story = {
  args: { label: 'FIRST SONG OF THE YEAR', value: 'The Night Bus Home (Live at the Lifeboat Station, Extended Version)', detail: 'Marlow Pike, 1 Jan at 00:04' },
}
