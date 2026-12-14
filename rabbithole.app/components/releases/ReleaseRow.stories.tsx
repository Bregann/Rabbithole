import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { release, releases } from '../../.storybook/world/sampleData'
import { View } from 'react-native'
import { expect, fn } from 'storybook/test'
import ReleaseRow from './ReleaseRow'

const meta = {
  component: ReleaseRow,
  args: { release: releases[1], expectedTrackCount: 10, grabbing: false, disabled: false, onGrab: fn() },
  decorators: [(Story) => <View style={{ padding: 24 }}><Story /></View>],
} satisfies Meta<typeof ReleaseRow>

export default meta
type Story = StoryObj<typeof meta>

export const Torrent: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Grab' }))
    await expect(args.onGrab).toHaveBeenCalledWith(releases[1])
  },
}

export const Recommended: Story = { args: { release: releases[0] } }

/** Lidarr's reasons it wouldn't pick it, with a size that looks like a transcode */
export const Rejected: Story = { args: { release: releases[3] } }

/** Soulseek is disconnected, so its releases can't be grabbed */
export const Unavailable: Story = {
  args: { release: release({ isUnavailable: true }) },
  play: async ({ canvas }) => {
    await expect(canvas.getByRole('button', { name: 'Grab' })).toHaveAttribute('aria-disabled', 'true')
  },
}

export const Grabbing: Story = { args: { grabbing: true } }

/** Another release is being grabbed */
export const Disabled: Story = { args: { disabled: true } }

export const LongTitle: Story = {
  args: { release: release({ title: 'The Lowlands - Paper Moons (Deluxe Anniversary Edition, Remastered) [2024] [FLAC 24-96] {WEB} (bonus tracks and demos)' }) },
}
