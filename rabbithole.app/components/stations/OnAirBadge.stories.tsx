import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect } from 'storybook/test'
import OnAirBadge from './OnAirBadge'

const meta = {
  component: OnAirBadge,
} satisfies Meta<typeof OnAirBadge>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {
  play: async ({ canvas }) => {
    await expect(canvas.getByText('ON AIR')).toBeVisible()
  },
}
