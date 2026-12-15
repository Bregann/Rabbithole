import IconButton from '@/components/common/IconButton'
import TextField from '@/components/common/TextField'
import { useTheme } from '@/context/themeContext'
import { Ref, useState } from 'react'
import { TextInputInstance, TextInputProps } from 'react-native'

interface PasswordFieldProps extends Omit<TextInputProps, 'style' | 'secureTextEntry'> {
  label?: string
  ref?: Ref<TextInputInstance>
}

/** A text field that hides what's typed, with a button to show it to check for typos */
export default function PasswordField(props: PasswordFieldProps) {
  const { theme } = useTheme()
  const [shown, setShown] = useState(false)

  return (
    <TextField
      {...props}
      secureTextEntry={!shown}
      trailing={(
        <IconButton
          icon={shown ? 'eyeOff' : 'eye'}
          label={shown ? 'Hide password' : 'Show password'}
          colour={theme.colours.muted}
          onPress={() => setShown((value) => !value)}
        />
      )}
    />
  )
}
