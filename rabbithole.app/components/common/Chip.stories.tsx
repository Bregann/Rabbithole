import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn } from 'storybook/test'
import Chip from './Chip'

const meta = { component: Chip, args: { label: 'Albums', onPress: fn() } } satisfies Meta<typeof Chip>

export default meta
type Story = StoryObj<typeof meta>

export const Active: Story = {
  args: { active: true },
  play: async ({ canvas }) => {
    await expect(canvas.getByRole('button', { name: 'Albums' })).toHaveAttribute('aria-pressed', 'true')
  },
}

export const Inactive: Story = { args: { active: false } }
