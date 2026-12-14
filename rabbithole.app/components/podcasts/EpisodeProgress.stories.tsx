import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import EpisodeProgress from './EpisodeProgress'

const meta = { component: EpisodeProgress } satisfies Meta<typeof EpisodeProgress>

export default meta
type Story = StoryObj<typeof meta>

export const NotStarted: Story = { args: { label: '42 MIN', fraction: 0 } }

export const HalfWay: Story = { args: { label: '21 MIN LEFT', fraction: 0.5 } }

export const NearlyDone: Story = { args: { label: '2 MIN LEFT', fraction: 0.95 } }
