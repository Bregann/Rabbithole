import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn } from 'storybook/test'
import YouTubeLinkForm from './YouTubeLinkForm'

const meta = {
  component: YouTubeLinkForm,
  args: { value: '', canDownload: false, downloading: false, onChange: fn(), onDownload: fn() },
} satisfies Meta<typeof YouTubeLinkForm>

export default meta
type Story = StoryObj<typeof meta>

export const Empty: Story = {
  play: async ({ canvas }) => {
    await expect(canvas.getByRole('button', { name: 'Download' })).toHaveAttribute('aria-disabled', 'true')
  },
}

export const ALink: Story = {
  args: { value: 'https://www.youtube.com/watch?v=harbour-session', canDownload: true },
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Download' }))
    await expect(args.onDownload).toHaveBeenCalledOnce()
  },
}

/** Enter in the field downloads too */
export const PressingEnter: Story = {
  args: { value: 'https://music.youtube.com/playlist?list=OLAK5uy_late-night', canDownload: true },
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.type(canvas.getByPlaceholderText('Paste a YouTube or YouTube Music link'), '{Enter}')
    await expect(args.onDownload).toHaveBeenCalledOnce()
  },
}

export const Downloading: Story = { args: { value: 'https://www.youtube.com/watch?v=harbour-session', canDownload: true, downloading: true } }
