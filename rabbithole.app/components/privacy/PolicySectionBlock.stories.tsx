import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { privacyPolicySections } from '@/constants/privacyPolicy'
import { View } from 'react-native'
import { expect } from 'storybook/test'
import PolicySectionBlock from './PolicySectionBlock'

const meta = {
  component: PolicySectionBlock,
  args: { section: privacyPolicySections[0] },
  decorators: [(Story) => <View style={{ maxWidth: 720, padding: 24 }}><Story /></View>],
} satisfies Meta<typeof PolicySectionBlock>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {
  play: async ({ canvas }) => {
    await expect(canvas.getByRole('heading', { name: privacyPolicySections[0].title })).toBeVisible()
  },
}

/** Every section of the real policy, as the privacy page shows them */
export const WholePolicy: Story = {
  render: () => <View>{privacyPolicySections.map((section) => <PolicySectionBlock key={section.title} section={section} />)}</View>,
}

export const Phone: Story = { globals: { viewport: { value: 'phone' } } }
