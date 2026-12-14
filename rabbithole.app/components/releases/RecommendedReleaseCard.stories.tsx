import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { release, releases } from '../../.storybook/world/sampleData'
import { View } from 'react-native'
import { expect, fn } from 'storybook/test'
import RecommendedReleaseCard from './RecommendedReleaseCard'

const meta = {
  component: RecommendedReleaseCard,
  args: { release: releases[0], expectedTrackCount: 10, grabbing: false, onGrab: fn() },
  decorators: [(Story) => <View style={{ padding: 24, maxWidth: 720 }}><Story /></View>],
} satisfies Meta<typeof RecommendedReleaseCard>

export default meta
type Story = StoryObj<typeof meta>

export const Soulseek: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Grab this release' }))
    await expect(args.onGrab).toHaveBeenCalledWith(releases[0])
  },
}

/** A torrent, with its seeders */
export const Torrent: Story = { args: { release: release({ protocol: 'Torrent', indexer: 'Nyaa', seeders: 14, leechers: 2, isRecommended: true }) } }

export const Grabbing: Story = { args: { grabbing: true } }

export const Phone: Story = { globals: { viewport: { value: 'phone' } } }
