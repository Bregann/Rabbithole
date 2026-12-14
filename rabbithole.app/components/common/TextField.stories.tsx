import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import TextField from './TextField'

const meta = { component: TextField } satisfies Meta<typeof TextField>

export default meta
type Story = StoryObj<typeof meta>

export const WithLabel: Story = { args: { label: 'Feed link', placeholder: 'https://example.com/feed.xml' } }

export const Placeholder: Story = { args: { placeholder: 'Search for an album or artist' } }

export const Filled: Story = { args: { label: 'ListenBrainz username', value: 'ben' } }
