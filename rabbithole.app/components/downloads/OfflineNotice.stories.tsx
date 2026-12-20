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

export const Phone: Story = {
  globals: { viewport: { value: 'phone' } },
}
