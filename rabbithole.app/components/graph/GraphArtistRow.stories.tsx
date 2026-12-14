import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { artistGraph } from '../../.storybook/world/sampleData'
import { expect, fn } from 'storybook/test'
import GraphArtistRow from './GraphArtistRow'

const meta = {
  component: GraphArtistRow,
  args: { artist: artistGraph.artists[1], onPress: fn() },
} satisfies Meta<typeof GraphArtistRow>

export default meta
type Story = StoryObj<typeof meta>

export const Related: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: /Fenwick Lane/ }))
    await expect(args.onPress).toHaveBeenCalledOnce()
  },
}

export const InLibrary: Story = { args: { artist: artistGraph.artists[0] } }

export const FurtherOut: Story = { args: { artist: artistGraph.artists[6] } }

export const NoPicture: Story = { args: { artist: { ...artistGraph.artists[2], pictureUrl: null } } }
