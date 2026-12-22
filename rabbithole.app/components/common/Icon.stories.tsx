import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { useTheme } from '@/context/themeContext'
import { Text, View } from 'react-native'
import Icon, { IconName } from './Icon'

// A Record, so a new icon that isn't listed here fails the type check
const iconNames = Object.keys({
  home: true, search: true, discover: true, library: true, playlists: true, settings: true, shuffle: true, heart: true,
  heartOutline: true, previous: true, next: true, play: true, pause: true, repeat: true, repeatOne: true, queue: true,
  volume: true, volumeMute: true, close: true, chevronDown: true, chevronLeft: true, chevronRight: true, more: true,
  plus: true, minus: true, trash: true, edit: true, check: true, disc: true, person: true, playNext: true, addToQueue: true,
  signOut: true, arrowUp: true, arrowDown: true, cast: true, speaker: true, tv: true, phone: true, radio: true,
  lyrics: true, download: true, downloaded: true, graph: true, refresh: true, stop: true, devices: true, laptop: true,
  browser: true, block: true, podcast: true, skipBack: true, skipForward: true, link: true, book: true, eye: true,
  eyeOff: true,
} satisfies Record<IconName, true>) as IconName[]

function AllIcons() {
  const { theme } = useTheme()

  return (
    <View style={{ flexDirection: 'row', flexWrap: 'wrap', gap: 16 }}>
      {iconNames.map((name) => (
        <View key={name} style={{ width: 96, alignItems: 'center', gap: 6 }}>
          <Icon name={name} colour={theme.colours.text} />
          <Text style={{ color: theme.colours.muted, fontFamily: theme.fonts.mono, fontSize: 11 }}>{name}</Text>
        </View>
      ))}
    </View>
  )
}

const meta = { component: Icon, args: { name: 'heart', size: 32, colour: 'currentColor' } } satisfies Meta<typeof Icon>

export default meta
type Story = StoryObj<typeof meta>

/** Every icon in the set */
export const All: Story = { render: () => <AllIcons /> }

export const Large: Story = { render: (args) => <ThemedIcon {...args} size={64} /> }

function ThemedIcon({ name, size }: { name: IconName, size?: number }) {
  const { theme } = useTheme()
  return <Icon name={name} size={size} colour={theme.colours.accent} />
}
