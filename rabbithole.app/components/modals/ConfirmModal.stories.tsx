import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn, screen, userEvent } from 'storybook/test'
import ConfirmModal from './ConfirmModal'

const meta = {
  component: ConfirmModal,
  args: {
    visible: true,
    title: 'Delete Late Night Drives?',
    message: 'It goes from Navidrome too. The songs stay in your library.',
    confirmLabel: 'Delete',
    onConfirm: fn(),
    onClose: fn(),
  },
} satisfies Meta<typeof ConfirmModal>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {
  play: async ({ args }) => {
    await userEvent.click(await screen.findByRole('button', { name: 'Delete' }))
    await expect(args.onConfirm).toHaveBeenCalledOnce()
    await userEvent.click(screen.getByRole('button', { name: 'Cancel' }))
    await expect(args.onClose).toHaveBeenCalledOnce()
  },
}

export const Working: Story = { args: { loading: true } }
