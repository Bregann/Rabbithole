import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn } from 'storybook/test'
import LinkListenBrainzCard from './LinkListenBrainzCard'

const meta = {
  component: LinkListenBrainzCard,
  args: { loading: false, onLink: fn() },
} satisfies Meta<typeof LinkListenBrainzCard>

export default meta
type Story = StoryObj<typeof meta>

/** Link stays off until there's a username, which is sent trimmed */
export const Empty: Story = {
  play: async ({ args, canvas, userEvent }) => {
    const link = canvas.getByRole('button', { name: 'Link' })
    await expect(link).toHaveAttribute('aria-disabled', 'true')
    await userEvent.type(canvas.getByLabelText('ListenBrainz username'), '  bregan  ')
    await userEvent.click(link)
    await expect(args.onLink).toHaveBeenCalledWith('bregan')
  },
}

export const Linking: Story = { args: { loading: true } }

export const Phone: Story = { globals: { viewport: { value: 'phone' } } }
