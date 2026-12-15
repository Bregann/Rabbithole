import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect } from 'storybook/test'
import TaskbarControls from './TaskbarControls'

const meta = { component: TaskbarControls } satisfies Meta<typeof TaskbarControls>

export default meta
type Story = StoryObj<typeof meta>

/** The buttons are the desktop app's, on the taskbar, so it draws nothing in the page */
export const RendersNothing: Story = {
  play: async ({ canvas }) => {
    await expect(canvas.queryByText(/./)).toBeNull()
  },
}
