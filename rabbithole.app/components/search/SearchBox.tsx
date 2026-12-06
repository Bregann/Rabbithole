import Icon from '@/components/common/Icon'
import IconButton from '@/components/common/IconButton'
import { useTheme } from '@/context/themeContext'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeSearchStyles } from '@/styles/searchStyles'
import { TextInput, View } from 'react-native'

interface SearchBoxProps {
  value: string
  onChange: (_value: string) => void
}

export default function SearchBox({ value, onChange }: SearchBoxProps) {
  const styles = useThemedStyles(makeSearchStyles)
  const { theme } = useTheme()

  return (
    <View style={styles.box}>
      <Icon name="search" size={20} colour={theme.colours.muted} />
      <TextInput
        value={value}
        onChangeText={onChange}
        placeholder="Songs, albums and artists"
        placeholderTextColor={theme.colours.subtle}
        selectionColor={theme.colours.accent}
        style={styles.input}
        autoCapitalize="none"
        autoCorrect={false}
        returnKeyType="search"
        accessibilityLabel="Search your library"
      />
      {value !== '' && <IconButton icon="close" label="Clear search" size={32} iconSize={16} colour={theme.colours.muted} onPress={() => onChange('')} />}
    </View>
  )
}
