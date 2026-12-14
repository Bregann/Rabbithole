import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn } from 'storybook/test'
import SoulseekStatusBar from './SoulseekStatusBar'

const meta = {
  component: SoulseekStatusBar,
  args: { state: 'Connected', server: 'vps.slsknet.org:2271', reconnecting: false, onReconnect: fn() },
} satisfies Meta<typeof SoulseekStatusBar>

export default meta
type Story = StoryObj<typeof meta>

export const Connected: Story = {}

export const Connecting: Story = { args: { state: 'Connecting' } }

export const Disconnected: Story = {
  args: { state: 'Disconnected' },
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Reconnect' }))
    await expect(args.onReconnect).toHaveBeenCalledOnce()
  },
}

export const Reconnecting: Story = { args: { state: 'Disconnected', reconnecting: true } }

/** slskd itself isn't answering */
export const Unreachable: Story = { args: { state: 'Unreachable', server: null } }
