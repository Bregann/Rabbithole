import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn } from 'storybook/test'
import UploadFileRow from './UploadFileRow'

const meta = {
  component: UploadFileRow,
  args: {
    file: { name: '03 - A Storm from the West.mp3', sizeBytes: 29_450_112, uri: 'blob:story' },
    onRemove: fn(),
  },
} satisfies Meta<typeof UploadFileRow>

export default meta
type Story = StoryObj<typeof meta>

export const Audio: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Remove 03 - A Storm from the West.mp3' }))
    await expect(args.onRemove).toHaveBeenCalledOnce()
  },
}

export const Cover: Story = { args: { file: { name: 'cover.jpg', sizeBytes: 412_000, uri: 'blob:story' } } }

/** While uploading the files can't change, so there's no remove button */
export const Uploading: Story = {
  args: { onRemove: undefined },
  play: async ({ canvas }) => {
    await expect(canvas.queryByRole('button')).toBeNull()
  },
}

export const LongName: Story = {
  args: { file: { name: 'The Lantern Keeper - Ada Wren - Unabridged - Read by Tomas Hale - Part 07 of 14.m4b', sizeBytes: 812_000_000, uri: 'blob:story' } },
}
