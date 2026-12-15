import Button from '@/components/common/Button'
import PasswordField from '@/components/common/PasswordField'
import TextField from '@/components/common/TextField'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeAuthStyles } from '@/styles/authStyles'
import { useRef, useState } from 'react'
import { Text, TextInputInstance, View } from 'react-native'

interface LoginFormProps {
  error: string | null
  submitting: boolean
  onSubmit: (_username: string, _password: string) => void
}

export default function LoginForm({ error, submitting, onSubmit }: LoginFormProps) {
  const styles = useThemedStyles(makeAuthStyles)
  const [username, setUsername] = useState('')
  const [password, setPassword] = useState('')
  const passwordRef = useRef<TextInputInstance>(null)
  const canSubmit = username.trim() !== '' && password !== '' && !submitting

  const submit = () => {
    if (canSubmit) {
      onSubmit(username, password)
    }
  }

  return (
    <View style={styles.form}>
      <TextField
        label="Username"
        value={username}
        onChangeText={setUsername}
        autoCapitalize="none"
        autoCorrect={false}
        autoComplete="username"
        textContentType="username"
        returnKeyType="next"
        submitBehavior="submit"
        onSubmitEditing={() => passwordRef.current?.focus()}
      />
      <PasswordField
        label="Password"
        ref={passwordRef}
        value={password}
        onChangeText={setPassword}
        autoComplete="current-password"
        textContentType="password"
        returnKeyType="go"
        onSubmitEditing={submit}
      />
      {error !== null && <Text style={styles.error} accessibilityLiveRegion="assertive">{error}</Text>}
      <Button label="Sign in" variant="primary" size="large" onPress={submit} disabled={!canSubmit} loading={submitting} />
    </View>
  )
}
