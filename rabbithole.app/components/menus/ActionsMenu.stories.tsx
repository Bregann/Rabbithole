import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn, screen, waitFor } from 'storybook/test'
import ActionsMenu from './ActionsMenu'
import MenuItem from './MenuItem'

const meta = {
  component: ActionsMenu,
  args: {
    anchor: null,
    title: 'Paper Moons',
    subtitle: 'The Lowlands',
    coverArtId: 'al-1',
    onClose: fn(),
    children: (compact: boolean) => (
      <>
        <MenuItem compact={compact} icon="play" label="Play" onPress={() => {}} />
        <MenuItem compact={compact} icon="shuffle" label="Shuffle" onPress={() => {}} />
      </>
    ),
  },
} satisfies Meta<typeof ActionsMenu>

export default meta
type Story = StoryObj<typeof meta>

/** Long-press or the "..." button: a sheet with the cover and name on top */
export const Sheet: Story = {
  play: async () => {
    await expect(await screen.findByRole('dialog', { name: 'Paper Moons' })).toBeVisible()
    await expect(screen.getByRole('menu', { name: 'Paper Moons' })).toBeVisible()
  },
}

/** A right-click on the desktop: a small menu at the pointer */
export const RightClick: Story = {
  args: { anchor: { x: 240, y: 180 } },
  play: async () => {
    // Hidden for a moment while it measures itself
    await waitFor(() => expect(screen.getByRole('menuitem', { name: 'Shuffle' })).toBeVisible())
    await expect(screen.queryByText('The Lowlands')).toBeNull()
  },
}

/** A phone has no right-click menu, so it's always the sheet */
export const RightClickOnPhone: Story = { args: { anchor: { x: 120, y: 180 } }, globals: { viewport: { value: 'phone' } } }
