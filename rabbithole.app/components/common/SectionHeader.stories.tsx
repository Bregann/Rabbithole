import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn } from 'storybook/test'
import SectionHeader from './SectionHeader'

const meta = { component: SectionHeader, args: { title: 'Recently played' } } satisfies Meta<typeof SectionHeader>

export default meta
type Story = StoryObj<typeof meta>

export const TitleOnly: Story = {}

export const Numbered: Story = { args: { number: '01' } }

export const WithLink: Story = {
  args: { number: '01', linkLabel: 'View history', onLinkPress: fn() },
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('link', { name: /View history/ }))
    await expect(args.onLinkPress).toHaveBeenCalledOnce()
  },
}
