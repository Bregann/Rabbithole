import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import Button from '@/components/common/Button'
import { Switch, View } from 'react-native'
import { expect, fn } from 'storybook/test'
import SettingRow from './SettingRow'
import SettingsSection from './SettingsSection'

const meta = {
  component: SettingsSection,
  args: {
    title: 'Playback',
    children: (
      <>
        <SettingRow label="Crossfade" hint="Fades one song into the next" inline>
          <Switch value={false} accessibilityLabel="Crossfade" />
        </SettingRow>
        <SettingRow label="Downloads" hint="2.4 GB on this device">
          <Button label="Manage downloads" onPress={fn()} />
        </SettingRow>
      </>
    ),
  },
  decorators: [(Story) => <View style={{ maxWidth: 640, padding: 24 }}><Story /></View>],
} satisfies Meta<typeof SettingsSection>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {
  play: async ({ canvas }) => {
    await expect(canvas.getByRole('heading', { name: 'Playback' })).toBeVisible()
  },
}

export const Phone: Story = { globals: { viewport: { value: 'phone' } } }
