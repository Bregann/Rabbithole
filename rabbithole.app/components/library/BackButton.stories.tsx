import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { worldActions } from '../../.storybook/world/world'
import { expect } from 'storybook/test'
import BackButton from './BackButton'

const meta = { component: BackButton } satisfies Meta<typeof BackButton>

export default meta
type Story = StoryObj<typeof meta>

/** Back to the page before */
export const WithHistory: Story = {
  beforeEach: () => {
    worldActions.router.canGoBack.mockReturnValue(true)
  },
  play: async ({ canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Back' }))
    await expect(worldActions.router.back).toHaveBeenCalledOnce()
  },
}

/** Opened from a link with nothing behind it: back goes Home */
export const DeepLink: Story = {
  beforeEach: () => {
    worldActions.router.canGoBack.mockReturnValue(false)
  },
  play: async ({ canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Back' }))
    await expect(worldActions.router.navigate).toHaveBeenCalledWith('/')
  },
}
