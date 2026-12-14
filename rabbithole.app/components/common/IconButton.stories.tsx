import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn } from 'storybook/test'
import IconButton from './IconButton'

const meta = { component: IconButton, args: { icon: 'heartOutline', label: 'Favourite', onPress: fn() } } satisfies Meta<typeof IconButton>

export default meta
type Story = StoryObj<typeof meta>

export const Plain: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Favourite' }))
    await expect(args.onPress).toHaveBeenCalledOnce()
  },
}

/** The round play button */
export const Solid: Story = { args: { icon: 'play', label: 'Play', variant: 'solid', size: 56, iconSize: 28 } }

export const Raised: Story = { args: { icon: 'more', label: 'More options', variant: 'raised' } }

export const Disabled: Story = {
  args: { icon: 'next', label: 'Next', disabled: true },
  play: async ({ canvas }) => {
    await expect(canvas.getByRole('button', { name: 'Next' })).toHaveAttribute('aria-disabled', 'true')
  },
}
