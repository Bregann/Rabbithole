import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn } from 'storybook/test'
import LibraryChips from './LibraryChips'

const meta = {
  component: LibraryChips,
  args: { view: 'albums', onChange: fn(), onOpenPodcasts: fn(), onOpenAudiobooks: fn() },
} satisfies Meta<typeof LibraryChips>

export default meta
type Story = StoryObj<typeof meta>

export const Albums: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await expect(canvas.getByRole('button', { name: 'Albums' })).toHaveAttribute('aria-pressed', 'true')
    await userEvent.click(canvas.getByRole('button', { name: 'Genres' }))
    await expect(args.onChange).toHaveBeenCalledWith('genres')
    await userEvent.click(canvas.getByRole('button', { name: 'Podcasts' }))
    await expect(args.onOpenPodcasts).toHaveBeenCalledOnce()
  },
}

export const Downloaded: Story = { args: { view: 'downloads' } }

export const Phone: Story = { globals: { viewport: { value: 'phone' } } }
