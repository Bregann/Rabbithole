import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { Text } from 'react-native'
import { expect, fn, screen, userEvent } from 'storybook/test'
import ModalSheet from './ModalSheet'

const meta = {
  component: ModalSheet,
  args: {
    visible: true,
    label: 'A sheet',
    onClose: fn(),
    children: <Text style={{ color: 'gray' }}>Whatever the sheet holds</Text>,
  },
} satisfies Meta<typeof ModalSheet>

export default meta
type Story = StoryObj<typeof meta>

/** Tapping the backdrop closes it */
export const Open: Story = {
  play: async ({ args }) => {
    await expect(await screen.findByRole('dialog', { name: 'A sheet' })).toBeVisible()
    await userEvent.click(screen.getByLabelText('Close'))
    await expect(args.onClose).toHaveBeenCalledOnce()
  },
}

/** Room for rows with buttons */
export const Wide: Story = { args: { wide: true } }

export const Closed: Story = {
  args: { visible: false },
  play: async () => {
    await expect(screen.queryByRole('dialog')).toBeNull()
  },
}
