import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect } from 'storybook/test'
import CacheStatusLabel from './CacheStatusLabel'

const meta = {
  component: CacheStatusLabel,
  args: { songId: 'so-1' },
} satisfies Meta<typeof CacheStatusLabel>

export default meta
type Story = StoryObj<typeof meta>

export const Stream: Story = {
  play: async ({ canvas }) => {
    await expect(canvas.getByText('STREAM')).toBeVisible()
  },
}

export const Caching: Story = {
  parameters: { world: { cache: { 'so-1': 0.64 } } },
  play: async ({ canvas }) => {
    await expect(canvas.getByText('64%')).toBeVisible()
  },
}

/** Caching, but the size isn't known yet */
export const CachingUnknownSize: Story = { parameters: { world: { cache: { 'so-1': Number.NaN } } } }

export const Cached: Story = { parameters: { world: { cache: { 'so-1': 'cached' } } } }

export const Downloaded: Story = { parameters: { world: { cache: { 'so-1': 'downloaded' } } } }
