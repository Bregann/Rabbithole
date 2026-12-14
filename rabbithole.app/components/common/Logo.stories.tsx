import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import Logo from './Logo'

const meta = { component: Logo } satisfies Meta<typeof Logo>

export default meta
type Story = StoryObj<typeof meta>

/** The rail's size */
export const Small: Story = { args: { size: 36 } }

/** The sign-in page's size */
export const Large: Story = { args: { size: 120 } }
