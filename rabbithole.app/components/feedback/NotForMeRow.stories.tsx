import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn } from 'storybook/test'
import NotForMeRow from './NotForMeRow'

const meta = {
  component: NotForMeRow,
  args: {
    item: { id: 1, kind: 'Artist', navidromeId: 'ar-9', name: 'Fenwick Lane', artistName: null, createdAt: '2026-11-02T18:00:00Z' },
    onOpen: fn() as (() => void) | null,
    onRemove: fn(),
  },
} satisfies Meta<typeof NotForMeRow>

export default meta
type Story = StoryObj<typeof meta>

export const Artist: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('link', { name: /Fenwick Lane/ }))
    await expect(args.onOpen).toHaveBeenCalledOnce()
    await userEvent.click(canvas.getByRole('button', { name: 'Take Fenwick Lane off Not for me' }))
    await expect(args.onRemove).toHaveBeenCalledOnce()
  },
}

/** Songs have no page of their own, so the row isn't a link */
export const Song: Story = {
  args: {
    item: { id: 2, kind: 'Song', navidromeId: 'so-4', name: 'Quiet Engine', artistName: 'The Lowlands', createdAt: '2026-12-01T09:30:00Z' },
    onOpen: null,
  },
  play: async ({ canvas }) => {
    await expect(canvas.queryByRole('link')).toBeNull()
  },
}
