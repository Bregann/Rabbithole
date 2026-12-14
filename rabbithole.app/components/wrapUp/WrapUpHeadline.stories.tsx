import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect } from 'storybook/test'
import WrapUpHeadline from './WrapUpHeadline'

const meta = {
  component: WrapUpHeadline,
  args: { minutes: 28_450, songCount: 2_134, artistCount: 412, albumCount: 688, daysListened: 331, compact: false },
} satisfies Meta<typeof WrapUpHeadline>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {
  play: async ({ canvas }) => {
    await expect(canvas.getByText('28,450')).toBeVisible()
  },
}

export const Phone: Story = { globals: { viewport: { value: 'phone' } }, args: { compact: true } }

/** A big year: the numbers still fit */
export const BigNumbers: Story = { args: { minutes: 412_880, songCount: 18_204, artistCount: 3_911, albumCount: 6_032 } }

export const FirstWeek: Story = { args: { minutes: 95, songCount: 28, artistCount: 9, albumCount: 11, daysListened: 2 } }
