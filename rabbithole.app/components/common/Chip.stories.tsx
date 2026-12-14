import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { fn } from 'storybook/test'
import Chip from './Chip'

const meta = { component: Chip, args: { label: 'Albums', onPress: fn() } } satisfies Meta<typeof Chip>

export default meta
type Story = StoryObj<typeof meta>

export const Active: Story = { args: { active: true } }

export const Inactive: Story = { args: { active: false } }
