import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn } from 'storybook/test'
import OnAirBar from './OnAirBar'

const meta = {
  component: OnAirBar,
  args: { stationName: 'Rabbithole Radio', onStop: fn() },
} satisfies Meta<typeof OnAirBar>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {
  play: async ({ args, canvas, userEvent }) => {
    await expect(canvas.getByText('ON AIR')).toBeVisible()
    await expect(canvas.getByText('Rabbithole Radio')).toBeVisible()
    await userEvent.click(canvas.getByRole('button', { name: 'Stop' }))
    await expect(args.onStop).toHaveBeenCalled()
  },
}

export const LongName: Story = {
  args: { stationName: 'The Very Long Playlist Name For Driving Around On A Sunday Afternoon Radio' },
}

export const Phone: Story = {
  globals: { viewport: { value: 'phone' } },
}
