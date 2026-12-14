import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn } from 'storybook/test'
import LibraryToolbar from './LibraryToolbar'

const meta = {
  component: LibraryToolbar,
  args: { countLabel: '1,032 ALBUMS', sortLabel: 'RECENTLY ADDED', onSortPress: fn() },
} satisfies Meta<typeof LibraryToolbar>

export default meta
type Story = StoryObj<typeof meta>

export const WithSort: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: /Change sort/ }))
    await expect(args.onSortPress).toHaveBeenCalledOnce()
  },
}

/** Playlists have no sort */
export const CountOnly: Story = {
  args: { countLabel: '7 PLAYLISTS', sortLabel: undefined, onSortPress: undefined },
  play: async ({ canvas }) => {
    await expect(canvas.queryByRole('button')).toBeNull()
  },
}
