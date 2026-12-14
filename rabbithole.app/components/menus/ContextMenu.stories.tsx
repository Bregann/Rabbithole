import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn, screen, userEvent } from 'storybook/test'
import ContextMenu from './ContextMenu'
import MenuItem from './MenuItem'

const onPlayNext = fn()

const meta = {
  component: ContextMenu,
  args: {
    anchor: { x: 200, y: 160 },
    label: 'Harbour Lights',
    onClose: fn(),
    children: (
      <>
        <MenuItem compact icon="playNext" label="Play next" onPress={onPlayNext} />
        <MenuItem compact icon="addToQueue" label="Add to queue" onPress={() => {}} />
        <MenuItem compact icon="block" label="Not for me" onPress={() => {}} destructive />
      </>
    ),
  },
} satisfies Meta<typeof ContextMenu>

export default meta
type Story = StoryObj<typeof meta>

// The menu is a modal, drawn outside the story's root, so these look through the whole page

export const AtThePointer: Story = {
  play: async ({ args }) => {
    await userEvent.click(await screen.findByRole('menuitem', { name: 'Play next' }))
    await expect(onPlayNext).toHaveBeenCalledOnce()
    // The backdrop: anywhere outside the menu
    await userEvent.click(screen.getByLabelText('Close menu'))
    await expect(args.onClose).toHaveBeenCalled()
  },
}

/** Near the right and bottom edges it opens up and to the left */
export const NearTheCorner: Story = { args: { anchor: { x: 1150, y: 860 } } }
