import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn } from 'storybook/test'
import StateView from './StateView'

const meta = { component: StateView } satisfies Meta<typeof StateView>

export default meta
type Story = StoryObj<typeof meta>

export const Loading: Story = { args: { kind: 'loading' } }

export const Empty: Story = { args: { kind: 'empty', message: 'Nothing yet. Request an album above, or from Discover and the artist graph.' } }

export const Error: Story = {
  args: { kind: 'error', message: 'Can\'t reach Rabbithole', onRetry: fn() },
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Try again' }))
    await expect(args.onRetry).toHaveBeenCalledOnce()
  },
}
