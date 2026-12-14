import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect } from 'storybook/test'
import DiscordPresence from './DiscordPresence'

const meta = { component: DiscordPresence } satisfies Meta<typeof DiscordPresence>

export default meta
type Story = StoryObj<typeof meta>

/** It only keeps Discord up to date in the desktop app, so it draws nothing */
export const RendersNothing: Story = {
  play: async ({ canvas }) => {
    await expect(canvas.queryByText(/./)).toBeNull()
  },
}
