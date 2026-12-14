import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { requestableAlbum } from '../../.storybook/world/sampleData'
import { expect, fn } from 'storybook/test'
import RequestableAlbumRow from './RequestableAlbumRow'

const meta = {
  component: RequestableAlbumRow,
  args: { album: requestableAlbum(), canRequest: true, pending: false, onRequest: fn(), onChooseRelease: fn(), onOpenLibraryAlbum: fn() },
} satisfies Meta<typeof RequestableAlbumRow>

export default meta
type Story = StoryObj<typeof meta>

export const Missing: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Request' }))
    await expect(args.onRequest).toHaveBeenCalledWith(args.album)
    await userEvent.click(canvas.getByRole('button', { name: 'Choose release' }))
    await expect(args.onChooseRelease).toHaveBeenCalledWith(args.album)
  },
}

/** The weekly allowance is used up */
export const AllowanceUsed: Story = {
  args: { canRequest: false },
  play: async ({ canvas }) => {
    await expect(canvas.getByRole('button', { name: 'Request' })).toHaveAttribute('aria-disabled', 'true')
  },
}

export const Requesting: Story = { args: { pending: true } }

export const AlreadyRequested: Story = {
  args: { album: requestableAlbum({ requestId: 9 }) },
  play: async ({ canvas }) => {
    await expect(canvas.queryByRole('button', { name: 'Request' })).toBeNull()
  },
}

export const InYourLibrary: Story = {
  args: { album: requestableAlbum({ libraryAlbumId: 'al-9' }) },
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'In your library' }))
    await expect(args.onOpenLibraryAlbum).toHaveBeenCalledWith('al-9')
  },
}

export const Phone: Story = { globals: { viewport: { value: 'phone' } } }
