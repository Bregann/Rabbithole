import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn } from 'storybook/test'
import OfflineNotice from './OfflineNotice'

const meta = {
  component: OfflineNotice,
  args: {
    message: 'Artists need a connection. What you\'ve downloaded still plays.',
    onShowDownloads: fn(),
  },
} satisfies Meta<typeof OfflineNotice>

export default meta
type Story = StoryObj<typeof meta>

/** In place of a page that needs the server */
export const WithDownloadsButton: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Show downloads' }))
    await expect(args.onShowDownloads).toHaveBeenCalledOnce()
  },
}

/** Above the downloaded playlists, which are already what's shown */
export const AboveDownloads: Story = {
  args: { message: 'Showing your downloaded playlists.', onShowDownloads: undefined },
  play: async ({ canvas }) => {
    await expect(canvas.queryByRole('button')).toBeNull()
  },
}

/** Android never says the connection is back, so the page offers to ask the server again */
export const WithTryAgain: Story = {
  args: { onRetry: fn() },
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Try again' }))
    await expect(args.onRetry).toHaveBeenCalledOnce()
  },
}

export const Retrying: Story = {
  args: { onRetry: fn(), retrying: true },
  play: async ({ canvas }) => {
    await expect(canvas.getByLabelText('Try again, loading')).toBeTruthy()
  },
}

export const Phone: Story = {
  args: { onRetry: fn() },
  globals: { viewport: { value: 'phone' } },
}

/** Both buttons on a phone: the words keep the notice's width, with the buttons below them */
export const PhoneWithBothButtons: Story = {
  args: { onRetry: fn() },
  globals: { viewport: { value: 'phone' } },
  play: async ({ canvas }) => {
    const title = canvas.getByRole('heading', { name: "You're offline" })
    const button = canvas.getByRole('button', { name: 'Try again' })
    await expect(title.getBoundingClientRect().width).toBeGreaterThan(button.getBoundingClientRect().width)
    await expect(button.getBoundingClientRect().top).toBeGreaterThan(title.getBoundingClientRect().bottom)
  },
}
