import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn } from 'storybook/test'
import PhoneTabBar from './PhoneTabBar'

const meta = {
  component: PhoneTabBar,
  args: { active: 'home', bottomInset: 0, onNavigate: fn() },
  globals: { viewport: { value: 'phone' } },
} satisfies Meta<typeof PhoneTabBar>

export default meta
type Story = StoryObj<typeof meta>

export const Home: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await expect(canvas.getByRole('tab', { name: 'Home' })).toHaveAttribute('aria-selected', 'true')
    await userEvent.click(canvas.getByRole('tab', { name: 'Search' }))
    await expect(args.onNavigate).toHaveBeenCalledWith('search')
  },
}

/** Playlists live under the Library tab on a phone */
export const Playlists: Story = {
  args: { active: 'playlists' },
  play: async ({ canvas }) => {
    await expect(canvas.getByRole('tab', { name: 'Library' })).toHaveAttribute('aria-selected', 'true')
  },
}

/** Room for the home bar on phones without a button */
export const WithInset: Story = { args: { bottomInset: 24 } }
