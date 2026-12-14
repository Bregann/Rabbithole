import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { useState } from 'react'
import { View } from 'react-native'
import { expect, fn } from 'storybook/test'
import SearchBox from './SearchBox'

const meta = {
  component: SearchBox,
  args: { value: '', onChange: fn() },
  // Keeps the typed text, as the search page does
  render: function Render(args) {
    const [value, setValue] = useState(args.value)
    return <SearchBox {...args} value={value} onChange={(next) => { args.onChange(next); setValue(next) }} />
  },
  decorators: [(Story) => <View style={{ maxWidth: 560, padding: 24 }}><Story /></View>],
} satisfies Meta<typeof SearchBox>

export default meta
type Story = StoryObj<typeof meta>

/** No clear button until there's something to clear */
export const Empty: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await expect(canvas.queryByRole('button', { name: 'Clear search' })).toBeNull()
    await userEvent.type(canvas.getByLabelText('Search your library'), 'harbour')
    await expect(args.onChange).toHaveBeenLastCalledWith('harbour')
  },
}

export const Typed: Story = {
  args: { value: 'harbour lights' },
  play: async ({ args, canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Clear search' }))
    await expect(args.onChange).toHaveBeenLastCalledWith('')
    await expect(canvas.queryByRole('button', { name: 'Clear search' })).toBeNull()
  },
}

/** Other pages search other things */
export const OtherPlaceholder: Story = { args: { placeholder: 'Podcasts by name', label: 'Search podcasts' } }

export const Phone: Story = { globals: { viewport: { value: 'phone' } } }
