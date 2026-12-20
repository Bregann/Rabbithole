import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { albumSongs, remoteDevice } from '../../.storybook/world/sampleData'
import { worldActions } from '../../.storybook/world/world'
import { Text, View } from 'react-native'
import { expect } from 'storybook/test'
import AppShell from './AppShell'

const meta = {
  component: AppShell,
  args: {
    children: (
      <View style={{ flex: 1, alignItems: 'center', justifyContent: 'center' }}>
        <Text style={{ color: 'gray' }}>The page</Text>
      </View>
    ),
  },
  parameters: {
    world: { player: { queue: albumSongs, index: 2, isPlaying: true }, progress: { position: 64, duration: albumSongs[2].durationSeconds } },
  },
  decorators: [(Story) => <View style={{ flex: 1, margin: -24 }}><Story /></View>],
} satisfies Meta<typeof AppShell>

export default meta
type Story = StoryObj<typeof meta>

/** The rail, the queue and the player bar */
export const Desktop: Story = {
  play: async ({ canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('link', { name: 'Discover' }))
    await expect(worldActions.router.navigate).toHaveBeenCalledWith('/discover')
  },
}

/** The tabs and the mini player */
export const Phone: Story = {
  globals: { viewport: { value: 'phone' } },
  play: async ({ canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('tab', { name: 'Library' }))
    await expect(worldActions.router.navigate).toHaveBeenCalledWith({ pathname: '/library', params: { view: 'playlists' } })
  },
}

/** Nothing playing: no mini player */
export const PhoneNothingPlaying: Story = {
  globals: { viewport: { value: 'phone' } },
  parameters: { world: { player: { queue: [], index: -1 } } },
}

/** Controlling another device: the player shows that device instead */
export const ControllingDesktop: Story = { parameters: { world: { remote: { controlled: remoteDevice() } } } }

export const ControllingPhone: Story = {
  globals: { viewport: { value: 'phone' } },
  parameters: { world: { remote: { controlled: remoteDevice() } } },
}

/** Signed out (the sign-in page): no chrome at all */
export const SignedOut: Story = {
  parameters: { world: { user: null } },
  play: async ({ canvas }) => {
    await expect(canvas.queryByRole('navigation')).toBeNull()
  },
}
