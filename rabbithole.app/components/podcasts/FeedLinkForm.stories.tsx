import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { useState } from 'react'
import { expect, fn } from 'storybook/test'
import FeedLinkForm from './FeedLinkForm'

const meta = {
  component: FeedLinkForm,
  args: { value: '', busy: false, onChange: fn(), onSubmit: fn() },
  // Keeps the typed text, as the page does
  render: function Render(args) {
    const [value, setValue] = useState(args.value)
    return <FeedLinkForm {...args} value={value} onChange={(next) => { args.onChange(next); setValue(next) }} />
  },
} satisfies Meta<typeof FeedLinkForm>

export default meta
type Story = StoryObj<typeof meta>

/** Follow stays off until there's a link */
export const Empty: Story = {
  play: async ({ args, canvas, userEvent }) => {
    const follow = canvas.getByRole('button', { name: 'Follow' })
    await expect(follow).toHaveAttribute('aria-disabled', 'true')
    await userEvent.type(canvas.getByLabelText('Feed link'), 'https://example.com/feed.xml')
    await expect(args.onChange).toHaveBeenLastCalledWith('https://example.com/feed.xml')
    await userEvent.click(follow)
    await expect(args.onSubmit).toHaveBeenCalledOnce()
  },
}

export const Following: Story = { args: { value: 'https://example.com/feed.xml', busy: true } }

export const Phone: Story = { globals: { viewport: { value: 'phone' } }, args: { value: 'https://example.com/feed.xml' } }
