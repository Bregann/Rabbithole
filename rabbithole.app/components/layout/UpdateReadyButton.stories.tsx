import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { View } from 'react-native'
import { expect, fn } from 'storybook/test'
import UpdateReadyButton from './UpdateReadyButton'

const meta = {
  component: UpdateReadyButton,
  args: { newVersion: '2026.1216.1', onPress: fn() },
  decorators: [(Story) => <View style={{ width: 72, padding: 12, alignItems: 'center' }}><Story /></View>],
} satisfies Meta<typeof UpdateReadyButton>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Restart to update to version 2026.1216.1' }))
    await expect(args.onPress).toHaveBeenCalled()
  },
}
