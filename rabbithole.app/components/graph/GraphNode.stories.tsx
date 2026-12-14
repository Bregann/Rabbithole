import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { artistGraph } from '../../.storybook/world/sampleData'
import { View } from 'react-native'
import { expect, fn } from 'storybook/test'
import GraphNode from './GraphNode'

const meta = {
  component: GraphNode,
  args: { point: { artist: artistGraph.artists[1], x: 120, y: 60, radius: 28 }, selected: false, onPress: fn() },
  // Nodes sit at a point on the canvas, so they need a box to sit in
  decorators: [(Story) => <View style={{ width: 240, height: 160 }}><Story /></View>],
} satisfies Meta<typeof GraphNode>

export default meta
type Story = StoryObj<typeof meta>

export const Related: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Fenwick Lane' }))
    await expect(args.onPress).toHaveBeenCalledOnce()
  },
}

export const Centre: Story = { args: { point: { artist: artistGraph.centre, x: 120, y: 60, radius: 44 } } }

/** Dimmed: the library already has them */
export const InLibrary: Story = {
  args: { point: { artist: artistGraph.artists[0], x: 120, y: 60, radius: 28 } },
  play: async ({ canvas }) => {
    await expect(canvas.getByRole('button', { name: 'Marlow Pike, in your library' })).toBeVisible()
  },
}

export const Selected: Story = { args: { selected: true } }

/** The outer ring has no name until picked */
export const FurtherOut: Story = { args: { point: { artist: artistGraph.artists[6], x: 120, y: 60, radius: 20 } } }
