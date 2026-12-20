import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { View } from 'react-native'
import { expect, fn } from 'storybook/test'
import IconRail from './IconRail'

const meta = {
  component: IconRail,
  args: { active: 'home', username: 'ben', onNavigate: fn() },
  decorators: [(Story) => <View style={{ height: 720, flexDirection: 'row' }}><Story /></View>],
} satisfies Meta<typeof IconRail>

export default meta
type Story = StoryObj<typeof meta>

export const Home: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await expect(canvas.getByRole('navigation', { name: 'Main' })).toBeVisible()
    await userEvent.click(canvas.getByRole('link', { name: 'Podcasts' }))
    await expect(args.onNavigate).toHaveBeenCalledWith('podcasts')
    await userEvent.click(canvas.getByRole('button', { name: 'Account and settings for ben' }))
    await expect(args.onNavigate).toHaveBeenLastCalledWith('settings')
  },
}

export const Settings: Story = { args: { active: 'settings' } }

/** On the Radio page, which has its own button */
export const Radio: Story = {
  args: { active: 'radio' },
  play: async ({ args, canvas, userEvent }) => {
    const radio = canvas.getByRole('link', { name: 'Radio' })
    await expect(radio).toHaveAttribute('aria-current', 'page')
    await userEvent.click(radio)
    await expect(args.onNavigate).toHaveBeenCalledWith('radio')
  },
}

/** On a page the rail has no button for, like an album */
export const NothingActive: Story = { args: { active: null } }

/** In the desktop app, once an update has downloaded */
export const UpdateReady: Story = {
  args: { updateReady: '2026.1216.1', onInstallUpdate: fn() },
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Restart to update to version 2026.1216.1' }))
    await expect(args.onInstallUpdate).toHaveBeenCalled()
  },
}
