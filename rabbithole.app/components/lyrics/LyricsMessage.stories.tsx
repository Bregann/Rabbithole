import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import LyricsMessage from './LyricsMessage'

const meta = {
  component: LyricsMessage,
  args: { title: 'Instrumental', message: 'No words in this one, just music.' },
} satisfies Meta<typeof LyricsMessage>

export default meta
type Story = StoryObj<typeof meta>

export const Instrumental: Story = {}

export const NoLyrics: Story = { args: { title: 'No lyrics', message: 'There aren\'t any lyrics for this song yet.' } }
