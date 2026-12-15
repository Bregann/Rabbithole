import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import IconButton from './IconButton'
import TextField from './TextField'

const meta = { component: TextField } satisfies Meta<typeof TextField>

export default meta
type Story = StoryObj<typeof meta>

export const WithLabel: Story = { args: { label: 'Feed link', placeholder: 'https://example.com/feed.xml' } }

export const Placeholder: Story = { args: { placeholder: 'Search for an album or artist' } }

export const Filled: Story = { args: { label: 'ListenBrainz username', value: 'ben' } }

/** A button inside the end of the field */
export const WithTrailingButton: Story = {
  args: { label: 'Feed link', value: 'https://example.com/feed.xml', trailing: <IconButton icon="close" label="Clear" onPress={() => {}} /> },
}
