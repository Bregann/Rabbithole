import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect } from 'storybook/test'
import UploadProgressBar from './UploadProgressBar'

const meta = {
  component: UploadProgressBar,
  args: { label: 'SENDING 3 OF 14 · 41 MB OF 212 MB', fraction: 0.19 },
} satisfies Meta<typeof UploadProgressBar>

export default meta
type Story = StoryObj<typeof meta>

export const Sending: Story = {
  play: async ({ canvas }) => {
    await expect(canvas.getByRole('progressbar', { name: 'Upload progress' })).toHaveAttribute('aria-valuenow', '19')
  },
}

export const Starting: Story = { args: { label: 'STARTING', fraction: 0 } }

export const Checking: Story = { args: { label: 'CHECKING THE FILES', fraction: 1 } }
