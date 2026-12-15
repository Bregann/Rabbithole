import { useTheme } from '@/context/themeContext'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeCommonStyles } from '@/styles/commonStyles'
import { ReactNode, Ref, useState } from 'react'
import { Text, TextInput, TextInputInstance, TextInputProps, View } from 'react-native'

interface TextFieldProps extends Omit<TextInputProps, 'style'> {
  label?: string
  ref?: Ref<TextInputInstance>
  /** A button inside the end of the field, e.g. show password */
  trailing?: ReactNode
}

export default function TextField({ label, ref, trailing, ...inputProps }: TextFieldProps) {
  const styles = useThemedStyles(makeCommonStyles)
  const { theme } = useTheme()
  const [focused, setFocused] = useState(false)

  return (
    <View style={{ gap: 8 }}>
      {label !== undefined && <Text style={styles.inputLabel}>{label.toUpperCase()}</Text>}
      <View style={styles.inputRow}>
        <TextInput
          {...inputProps}
          ref={ref}
          accessibilityLabel={label ?? inputProps.placeholder}
          placeholderTextColor={theme.colours.subtle}
          selectionColor={theme.colours.accent}
          style={[styles.input, focused && styles.inputFocused, trailing !== undefined && styles.inputWithTrailing]}
          onFocus={(event) => {
            setFocused(true)
            inputProps.onFocus?.(event)
          }}
          onBlur={(event) => {
            setFocused(false)
            inputProps.onBlur?.(event)
          }}
        />
        {trailing !== undefined && <View style={styles.inputTrailing}>{trailing}</View>}
      </View>
    </View>
  )
}
