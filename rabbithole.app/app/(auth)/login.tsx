import LoginForm from '@/components/auth/LoginForm'
import Logo from '@/components/common/Logo'
import { useAuth } from '@/context/authContext'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeAuthStyles } from '@/styles/authStyles'
import { useState } from 'react'
import { useRouter } from 'expo-router'
import { KeyboardAvoidingView, Pressable, ScrollView, Text, View } from 'react-native'

export default function LoginScreen() {
  const styles = useThemedStyles(makeAuthStyles)
  const { login } = useAuth()
  const router = useRouter()
  const [error, setError] = useState<string | null>(null)
  const [submitting, setSubmitting] = useState(false)

  const submit = async (username: string, password: string) => {
    setSubmitting(true)
    setError(null)
    const message = await login(username, password)

    // On success the protected routes take over and this screen unmounts
    if (message !== null) {
      setError(message)
      setSubmitting(false)
    }
  }

  return (
    // 'padding' works on both platforms now Android is edge-to-edge (the window no longer resizes for the keyboard)
    <KeyboardAvoidingView style={styles.screen} behavior="padding">
      <ScrollView contentContainerStyle={styles.scroll} keyboardShouldPersistTaps="handled">
        <View style={styles.card}>
          <View style={styles.brand}>
            <Logo size={88} />
            <Text style={styles.wordmark}>Rabbithole</Text>
            <Text style={styles.tagline}>Sign in with your Navidrome account</Text>
          </View>
          <LoginForm error={error} submitting={submitting} onSubmit={submit} />
          <Text style={styles.footnote}>SAME USERNAME AND PASSWORD AS NAVIDROME</Text>
          <Pressable onPress={() => router.push('/privacy')} accessibilityRole="link" style={styles.privacyLink}>
            <Text style={styles.privacyLinkText}>PRIVACY POLICY</Text>
          </Pressable>
        </View>
      </ScrollView>
    </KeyboardAvoidingView>
  )
}
