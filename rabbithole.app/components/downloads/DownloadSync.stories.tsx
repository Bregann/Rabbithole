import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect } from 'storybook/test'
import DownloadSync from './DownloadSync'

const meta = {
  component: DownloadSync,
  args: { username: 'ben' },
} satisfies Meta<typeof DownloadSync>

export default meta
type Story = StoryObj<typeof meta>

/** It only keeps downloads in step with Navidrome, so it draws nothing */
export const RendersNothing: Story = {
  play: async ({ canvas }) => {
    await expect(canvas.queryByText(/./)).toBeNull()
  },
}
