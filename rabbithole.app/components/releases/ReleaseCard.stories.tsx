import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { release, releases } from '../../.storybook/world/sampleData'
import { View } from 'react-native'
import { expect, fn } from 'storybook/test'
import ReleaseCard from './ReleaseCard'

const meta = {
  component: ReleaseCard,
  args: { release: releases[1], expectedTrackCount: 10, grabbing: false, disabled: false, onGrab: fn() },
  globals: { viewport: { value: 'phone' } },
  decorators: [(Story) => <View style={{ padding: 16 }}><Story /></View>],
} satisfies Meta<typeof ReleaseCard>

export default meta
type Story = StoryObj<typeof meta>

export const Torrent: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Grab' }))
    await expect(args.onGrab).toHaveBeenCalledWith(releases[1])
  },
}

export const Recommended: Story = { args: { release: releases[0] } }

export const Rejected: Story = { args: { release: releases[3] } }

export const Unavailable: Story = {
  args: { release: release({ isUnavailable: true }) },
  play: async ({ canvas }) => {
    await expect(canvas.getByText('UNAVAILABLE · SOULSEEK IS DISCONNECTED')).toBeVisible()
    await expect(canvas.getByRole('button', { name: 'Grab' })).toHaveAttribute('aria-disabled', 'true')
  },
}

export const Grabbing: Story = { args: { grabbing: true } }
