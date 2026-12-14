import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn } from 'storybook/test'
import WrapUpHeader from './WrapUpHeader'

const meta = {
  component: WrapUpHeader,
  args: { title: '2026 so far', years: [2026, 2025, 2024], selectedYear: 2026, importing: false, compact: false, onSelectYear: fn() },
} satisfies Meta<typeof WrapUpHeader>

export default meta
type Story = StoryObj<typeof meta>

export const ThisYear: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await expect(canvas.getByRole('button', { name: '2026' })).toHaveAttribute('aria-pressed', 'true')
    await userEvent.click(canvas.getByRole('button', { name: '2024' }))
    await expect(args.onSelectYear).toHaveBeenCalledWith(2024)
  },
}

export const PastYear: Story = { args: { title: '2025', selectedYear: 2025 } }

/** With only one year there's nothing to switch between */
export const OneYear: Story = {
  args: { years: [2026] },
  play: async ({ canvas }) => {
    await expect(canvas.queryByRole('button')).toBeNull()
  },
}

/** ListenBrainz history still coming in */
export const Importing: Story = { args: { importing: true } }

export const Phone: Story = { globals: { viewport: { value: 'phone' } }, args: { compact: true, importing: true } }
