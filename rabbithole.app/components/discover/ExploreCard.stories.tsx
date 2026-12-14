import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn } from 'storybook/test'
import ExploreCard from './ExploreCard'

const meta = {
  component: ExploreCard,
  args: {
    startingArtists: ['The Lowlands', 'Marlow Pike', 'Neon Orchard'],
    graphEnabled: true,
    requestsEnabled: true,
    onOpenGraph: fn(),
    onOpenRequests: fn(),
  },
} satisfies Meta<typeof ExploreCard>

export default meta
type Story = StoryObj<typeof meta>

export const GraphAndRequests: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Around Marlow Pike' }))
    await expect(args.onOpenGraph).toHaveBeenCalledWith('Marlow Pike')
    await userEvent.click(canvas.getByRole('button', { name: 'Requests' }))
    await expect(args.onOpenRequests).toHaveBeenCalledOnce()
  },
}

/** Without Deezer there's no graph, so it only offers requests */
export const RequestsOnly: Story = {
  args: { graphEnabled: false },
  play: async ({ canvas }) => {
    await expect(canvas.queryByRole('button', { name: /Around/ })).toBeNull()
  },
}

export const Phone: Story = { globals: { viewport: { value: 'phone' } } }
