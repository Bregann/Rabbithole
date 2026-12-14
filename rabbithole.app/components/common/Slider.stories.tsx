import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { fn } from 'storybook/test'
import { View } from 'react-native'
import Slider from './Slider'

const meta = {
  component: Slider,
  args: { value: 0.35, label: 'Seek', onChange: fn(), onChanging: fn() },
  decorators: [(Story) => <View style={{ width: 360, paddingVertical: 12 }}><Story /></View>],
} satisfies Meta<typeof Slider>

export default meta
type Story = StoryObj<typeof meta>

export const Seek: Story = {}

/** The lighter bar behind is how much of the song is saved on the device */
export const WithCachedPart: Story = { args: { secondaryValue: 0.8 } }

export const Volume: Story = { args: { value: 0.7, fill: 'text', label: 'Volume', knobSize: 10 } }

export const Start: Story = { args: { value: 0 } }

export const End: Story = { args: { value: 1 } }
