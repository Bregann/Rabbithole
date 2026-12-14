import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn, screen, userEvent } from 'storybook/test'
import TextInputModal from './TextInputModal'

const meta = {
  component: TextInputModal,
  args: {
    title: 'Rename playlist',
    label: 'Name',
    initialValue: 'Late Night Drives',
    confirmLabel: 'Save',
    onConfirm: fn(),
    onClose: fn(),
  },
} satisfies Meta<typeof TextInputModal>

export default meta
type Story = StoryObj<typeof meta>

/** Starts from the current name; what's saved is trimmed */
export const Rename: Story = {
  play: async ({ args }) => {
    const field = await screen.findByLabelText('Name')
    await userEvent.clear(field)
    await userEvent.type(field, '  Night Drives  ')
    await userEvent.click(screen.getByRole('button', { name: 'Save' }))
    await expect(args.onConfirm).toHaveBeenCalledWith('Night Drives')
  },
}

/** Save is off while the name is empty */
export const NewPlaylist: Story = {
  args: { title: 'New playlist', initialValue: '', confirmLabel: 'Create' },
  play: async () => {
    await expect(await screen.findByRole('button', { name: 'Create' })).toHaveAttribute('aria-disabled', 'true')
  },
}

export const Saving: Story = { args: { loading: true } }
