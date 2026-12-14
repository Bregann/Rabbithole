import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import AudiobookProgress from './AudiobookProgress'

const meta = {
  component: AudiobookProgress,
  args: { label: '2 HR 10 MIN LEFT', fraction: 0.42 },
} satisfies Meta<typeof AudiobookProgress>

export default meta
type Story = StoryObj<typeof meta>

export const Started: Story = {}

/** No bar before the first listen */
export const NotStarted: Story = { args: { label: '9 HR 41 MIN', fraction: 0 } }

export const Finished: Story = { args: { label: 'FINISHED', fraction: 1 } }
