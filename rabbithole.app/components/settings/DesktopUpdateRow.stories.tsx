import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { View } from 'react-native'
import { expect, fn } from 'storybook/test'
import DesktopUpdateRow from './DesktopUpdateRow'

const meta = {
  component: DesktopUpdateRow,
  args: {
    status: { version: '2026.1215.1', state: 'upToDate', newVersion: null, percent: null, checkedAt: 1_797_000_000_000 },
    onCheck: fn(),
    onInstall: fn(),
  },
  decorators: [(Story) => <View style={{ maxWidth: 640, padding: 24 }}><Story /></View>],
} satisfies Meta<typeof DesktopUpdateRow>

export default meta
type Story = StoryObj<typeof meta>

export const UpToDate: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await expect(canvas.getByText('Version 2026.1215.1')).toBeVisible()
    await userEvent.click(canvas.getByRole('button', { name: 'Check for updates' }))
    await expect(args.onCheck).toHaveBeenCalled()
  },
}

/** Before the first check has finished */
export const NotCheckedYet: Story = { args: { status: { ...meta.args.status, state: 'idle', checkedAt: null } } }

export const Checking: Story = {
  args: { status: { ...meta.args.status, state: 'checking' } },
  play: async ({ canvas }) => {
    await expect(canvas.getByRole('button', { name: /Check for updates/ })).toBeDisabled()
    await expect(canvas.getByText('Checking for updates')).toBeVisible()
  },
}

export const Downloading: Story = {
  args: { status: { ...meta.args.status, state: 'downloading', newVersion: '2026.1216.1', percent: 42 } },
}

export const ReadyToInstall: Story = {
  args: { status: { ...meta.args.status, state: 'ready', newVersion: '2026.1216.1' } },
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Restart to update' }))
    await expect(args.onInstall).toHaveBeenCalled()
  },
}

export const CheckFailed: Story = { args: { status: { ...meta.args.status, state: 'failed' } } }

/** Run from the source: it can't update itself, so there's no button */
export const DevelopmentCopy: Story = {
  args: { status: { ...meta.args.status, version: '1.0.0', state: 'unavailable', checkedAt: null } },
  play: async ({ canvas }) => {
    await expect(canvas.queryByRole('button')).toBeNull()
  },
}

export const Phone: Story = { globals: { viewport: { value: 'phone' } }, args: ReadyToInstall.args }
