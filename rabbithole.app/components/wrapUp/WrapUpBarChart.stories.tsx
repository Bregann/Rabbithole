import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { HOUR_LABELS, HOUR_NAMES, MONTH_LABELS, MONTH_NAMES, WEEKDAY_LABELS, WEEKDAY_NAMES } from '@/helpers/ui/wrapUpHelper'
import { View } from 'react-native'
import { expect } from 'storybook/test'
import WrapUpBarChart from './WrapUpBarChart'

const months = [620, 540, 710, 480, 655, 590, 820, 1_240, 690, 730, 610, 300]
const hours = [40, 12, 0, 0, 0, 0, 5, 60, 120, 90, 70, 65, 110, 80, 60, 70, 95, 140, 180, 220, 260, 240, 160, 90]
const weekdays = [820, 760, 790, 810, 1_050, 1_320, 1_180]

const meta = {
  component: WrapUpBarChart,
  args: { title: 'Month by month', values: months, labels: MONTH_LABELS, names: MONTH_NAMES, height: 140 },
  decorators: [(Story) => <View style={{ padding: 24, maxWidth: 720 }}><Story /></View>],
} satisfies Meta<typeof WrapUpBarChart>

export default meta
type Story = StoryObj<typeof meta>

/** The readout names the peak, or the bar hovered; a click pins a bar until it's clicked again */
export const Months: Story = {
  play: async ({ canvas, userEvent }) => {
    await expect(canvas.getByText('AUGUST · 1,240 MINUTES')).toBeVisible()
    const april = canvas.getByRole('button', { name: 'April: 480 minutes' })
    await userEvent.hover(april)
    await expect(canvas.getByText('APRIL · 480 MINUTES')).toBeVisible()
    await userEvent.unhover(april)
    await expect(canvas.getByText('AUGUST · 1,240 MINUTES')).toBeVisible()

    const march = canvas.getByRole('button', { name: 'March: 710 minutes' })
    await userEvent.click(march)
    await expect(canvas.getByText('MARCH · 710 MINUTES')).toBeVisible()
    await userEvent.unhover(march)
    await expect(canvas.getByText('MARCH · 710 MINUTES')).toBeVisible()
    await userEvent.click(march)
    await userEvent.unhover(march)
    await expect(canvas.getByText('AUGUST · 1,240 MINUTES')).toBeVisible()
  },
}

/** 24 bars with a label every six hours; empty hours have no bar */
export const Hours: Story = {
  args: { title: 'Through the day', values: hours, labels: HOUR_LABELS, names: HOUR_NAMES, height: 110 },
}

export const Weekdays: Story = {
  args: { title: 'Through the week', values: weekdays, labels: WEEKDAY_LABELS, names: WEEKDAY_NAMES, height: 110 },
}

/** Nothing listened: no peak, no readout */
export const Empty: Story = {
  args: { values: months.map(() => 0) },
  play: async ({ canvas }) => {
    await expect(canvas.queryByText(/MINUTES/)).toBeNull()
  },
}

/** One minute against hundreds still shows a sliver */
export const TinyValues: Story = { args: { values: [1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 400] } }

export const Phone: Story = { globals: { viewport: { value: 'phone' } }, args: { height: 110 } }
