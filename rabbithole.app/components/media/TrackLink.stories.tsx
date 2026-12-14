import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeCommonStyles } from '@/styles/commonStyles'
import { expect, fn } from 'storybook/test'
import TrackLink from './TrackLink'

type Args = Omit<Parameters<typeof TrackLink>[0], 'textStyle'>

/** Takes the row's artist text style, as a track row does */
function ArtistLink(args: Args) {
  const styles = useThemedStyles(makeCommonStyles)
  return <TrackLink {...args} textStyle={styles.trackArtist} />
}

const meta = {
  component: ArtistLink,
  args: { label: 'The Lowlands', onPress: fn() },
} satisfies Meta<typeof ArtistLink>

export default meta
type Story = StoryObj<typeof meta>

export const Link: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('link', { name: 'Go to The Lowlands' }))
    await expect(args.onPress).toHaveBeenCalledOnce()
  },
}

/** Nowhere to go (a song with no album id): plain text */
export const PlainText: Story = {
  args: { onPress: undefined },
  play: async ({ canvas }) => {
    await expect(canvas.queryByRole('link')).toBeNull()
  },
}
