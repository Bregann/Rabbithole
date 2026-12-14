import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { artistGraph } from '../../.storybook/world/sampleData'
import { expect, fn } from 'storybook/test'
import ArtistGraphCanvas from './ArtistGraphCanvas'

const meta = {
  component: ArtistGraphCanvas,
  args: { graph: artistGraph, selectedId: null, onSelect: fn() },
} satisfies Meta<typeof ArtistGraphCanvas>

export default meta
type Story = StoryObj<typeof meta>

/** Artists the library has are dimmed; the outer ring has no names until picked */
export const Default: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(await canvas.findByRole('button', { name: 'Fenwick Lane' }))
    await expect(args.onSelect).toHaveBeenCalledWith(3)
  },
}

/** The picked artist's links light up */
export const Selected: Story = { args: { selectedId: 3 } }

/** An outer ring artist shows its name once picked */
export const SelectedFurtherOut: Story = {
  args: { selectedId: 8 },
  play: async ({ canvas }) => {
    await expect(await canvas.findByText('Weather Station')).toBeVisible()
  },
}
