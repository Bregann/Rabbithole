import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { notificationHelper } from '@/helpers/ui/notificationHelper'
import { expect } from 'storybook/test'
import ToastHost from './ToastHost'

const meta = { component: ToastHost } satisfies Meta<typeof ToastHost>

export default meta
type Story = StoryObj<typeof meta>

export const Success: Story = {
  play: async ({ canvas }) => {
    notificationHelper.success('Downloading. It shows up in your library once Navidrome finds it')
    await expect(await canvas.findByText(/Downloading/)).toBeVisible()
  },
}

export const Error: Story = {
  play: async ({ canvas }) => {
    notificationHelper.error('Can\'t reach Rabbithole')
    await expect(await canvas.findByText('Can\'t reach Rabbithole')).toBeVisible()
  },
}

/** Only the last three show at once */
export const Several: Story = {
  play: async ({ canvas }) => {
    ['Added to Late Night Drives', 'Removed from the queue', 'Saved your top 100', 'Requested Harbour Wall'].forEach((message) => notificationHelper.success(message))
    await expect(await canvas.findByText('Requested Harbour Wall')).toBeVisible()
    await expect(canvas.queryByText('Added to Late Night Drives')).toBeNull()
  },
}
