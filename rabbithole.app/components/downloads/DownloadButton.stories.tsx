import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn } from 'storybook/test'
import DownloadButton from './DownloadButton'

const meta = {
  component: DownloadButton,
  args: { status: { state: 'none', downloadedSongs: 0, totalSongs: 12, bytes: 0 }, onPress: fn() },
} satisfies Meta<typeof DownloadButton>

export default meta
type Story = StoryObj<typeof meta>

export const NotDownloaded: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button'))
    await expect(args.onPress).toHaveBeenCalledOnce()
  },
}

export const Downloading: Story = {
  args: { status: { state: 'downloading', downloadedSongs: 3, totalSongs: 12, bytes: 92_000_000 } },
  play: async ({ canvas }) => {
    await expect(canvas.getByText('3/12')).toBeVisible()
  },
}

export const Downloaded: Story = { args: { status: { state: 'downloaded', downloadedSongs: 12, totalSongs: 12, bytes: 368_000_000 } } }

/** Some songs failed and will be tried again */
export const Incomplete: Story = { args: { status: { state: 'incomplete', downloadedSongs: 9, totalSongs: 12, bytes: 270_000_000 } } }
