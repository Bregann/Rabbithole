import Icon from '@/components/common/Icon'
import IconButton from '@/components/common/IconButton'
import { useTheme } from '@/context/themeContext'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeSearchStyles } from '@/styles/searchStyles'
import { TextInput, View } from 'react-native'

interface SearchBoxProps {
  value: string
  onChange: (_value: string) => void
  placeholder?: string
  /** Read out by screen readers */
  label?: string
}

export default function SearchBox({ value, onChange, placeholder = 'Songs, albums and artists', label = 'Search your library' }: SearchBoxProps) {
  const styles = useThemedStyles(makeSearchStyles)
  const { theme } = useTheme()

  return (
    <View style={styles.box}>
      <Icon name="search" size={20} colour={theme.colours.muted} />
      <TextInput
        value={value}
        onChangeText={onChange}
        placeholder={placeholder}
        placeholderTextColor={theme.colours.subtle}
        selectionColor={theme.colours.accent}
        style={styles.input}
        autoCapitalize="none"
        autoCorrect={false}
        returnKeyType="search"
        accessibilityLabel={label}
      />
      {value !== '' && <IconButton icon="close" label="Clear search" size={32} iconSize={16} colour={theme.colours.muted} onPress={() => onChange('')} />}
    </View>
  )
}
