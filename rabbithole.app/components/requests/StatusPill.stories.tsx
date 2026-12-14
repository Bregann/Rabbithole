import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { View } from 'react-native'
import StatusPill from './StatusPill'

const meta = {
  component: StatusPill,
  args: { label: 'IN YOUR LIBRARY', tone: 'positive' },
  decorators: [(Story) => <View style={{ padding: 24, alignItems: 'flex-start' }}><Story /></View>],
} satisfies Meta<typeof StatusPill>

export default meta
type Story = StoryObj<typeof meta>

export const Positive: Story = {}

export const Warning: Story = { args: { label: 'DOWNLOADING 42%', tone: 'warning' } }

export const Negative: Story = { args: { label: 'FAILED', tone: 'negative' } }

export const Neutral: Story = { args: { label: 'REQUESTED', tone: 'neutral' } }
