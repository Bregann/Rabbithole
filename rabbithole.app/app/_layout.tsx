// Per-weight imports so only these TTFs end up in the bundle
import { BricolageGrotesque_600SemiBold } from '@expo-google-fonts/bricolage-grotesque/600SemiBold'
import { BricolageGrotesque_800ExtraBold } from '@expo-google-fonts/bricolage-grotesque/800ExtraBold'
import { Inter_400Regular } from '@expo-google-fonts/inter/400Regular'
import { Inter_500Medium } from '@expo-google-fonts/inter/500Medium'
import { Inter_600SemiBold } from '@expo-google-fonts/inter/600SemiBold'
import { JetBrainsMono_500Medium } from '@expo-google-fonts/jetbrains-mono/500Medium'
import { QueryClient } from '@tanstack/react-query'
import { PersistQueryClientProvider } from '@tanstack/react-query-persist-client'
import { useFonts } from 'expo-font'
import { Stack } from 'expo-router'
import * as SplashScreen from 'expo-splash-screen'
import { StatusBar } from 'expo-status-bar'
import { useEffect } from 'react'
import { GestureHandlerRootView } from 'react-native-gesture-handler'

import ToastHost from '@/components/common/ToastHost'
import AppShell from '@/components/layout/AppShell'
import DiscordPresence from '@/components/player/DiscordPresence'
import TaskbarControls from '@/components/player/TaskbarControls'
import DownloadSync from '@/components/downloads/DownloadSync'
import YouTubeLibrarySync from '@/components/requests/YouTubeLibrarySync'
import { AuthProvider, useAuth } from '@/context/authContext'
import { CollectionActionsProvider } from '@/context/collectionActionsContext'
import { DeviceSettingsProvider } from '@/context/deviceSettingsContext'
import { PlayerProvider } from '@/context/playerContext'
import { RemoteProvider } from '@/context/remoteContext'
import { SongActionsProvider } from '@/context/songActionsContext'
import { ThemeProvider, useTheme } from '@/context/themeContext'
import { isUnreachableError } from '@/helpers/api/apiClient'
import { queryPersistOptions, SAVED_QUERY_GC_TIME } from '@/helpers/api/queryPersister'
import { useResponsive } from '@/hooks/ui/useResponsive'
import { useHiddenScrollbars } from '@/hooks/ui/useHiddenScrollbars'
import { useIgnoredSecondaryMouseUp } from '@/hooks/ui/useIgnoredSecondaryMouseUp'
import { useCastInit } from '@/hooks/player/useCast'

export { ErrorBoundary } from 'expo-router'

SplashScreen.preventAutoHideAsync()

const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      staleTime: 60 * 1000,
      gcTime: SAVED_QUERY_GC_TIME,
      // No answer from the server isn't tried again: the page shows what's downloaded straight away instead
      retry: (failureCount, error) => failureCount < 1 && !isUnreachableError(error),
      refetchOnWindowFocus: false,
      // Ask even when the device says there's no connection: the request fails at once, which marks the app offline so
      // pages show what's downloaded (otherwise the web pauses them and they sit empty)
      networkMode: 'always',
    },
  },
})

export default function RootLayout() {
  return (
    <GestureHandlerRootView style={{ flex: 1 }}>
      {/* Shows what the app had last time while it loads afresh (helpers/api/queryPersister) */}
      <PersistQueryClientProvider client={queryClient} persistOptions={queryPersistOptions}>
        <ThemeProvider>
          <AuthProvider>
            <DeviceSettingsProvider>
              <PlayerProvider>
                <RemoteProvider>
                  <RootNavigator />
                </RemoteProvider>
              </PlayerProvider>
            </DeviceSettingsProvider>
          </AuthProvider>
        </ThemeProvider>
      </PersistQueryClientProvider>
    </GestureHandlerRootView>
  )
}

function RootNavigator() {
  const { theme, isLoaded } = useTheme()
  const { user, isLoading } = useAuth()
  const { isDesktop } = useResponsive()
  useHiddenScrollbars()
  useIgnoredSecondaryMouseUp()
  useCastInit()
  const [fontsLoaded, fontError] = useFonts({
    BricolageGrotesque_600SemiBold,
    BricolageGrotesque_800ExtraBold,
    Inter_400Regular,
    Inter_500Medium,
    Inter_600SemiBold,
    JetBrainsMono_500Medium,
  })

  // Fall back to system fonts rather than hang on the splash screen if a font fails
  const ready = isLoaded && !isLoading && (fontsLoaded || fontError !== null)
  const signedIn = user !== null

  useEffect(() => {
    if (ready) {
      SplashScreen.hideAsync()
    }
  }, [ready])

  if (!ready) {
    return null
  }

  return (
    <SongActionsProvider>
      <CollectionActionsProvider>
        <AppShell>
          <Stack
            screenOptions={{
              headerShown: false,
              contentStyle: { backgroundColor: theme.colours.background },
              animation: isDesktop ? 'none' : 'default',
            }}
          >
            <Stack.Protected guard={signedIn}>
              <Stack.Screen name="(tabs)" />
              <Stack.Screen name="(stack)/album/[id]" />
              <Stack.Screen name="(stack)/artist/[id]" />
              <Stack.Screen name="(stack)/genre/[name]" />
              <Stack.Screen name="(stack)/years/[range]" />
              <Stack.Screen name="(stack)/playlist/[id]" />
              <Stack.Screen name="(stack)/radio/[kind]/[id]" />
              <Stack.Screen name="(stack)/stations" />
              <Stack.Screen name="(stack)/made-for-you/[id]" />
              <Stack.Screen name="(stack)/graph" />
              <Stack.Screen name="(stack)/requests" />
              <Stack.Screen name="(stack)/request-artist/[id]" />
              <Stack.Screen name="(stack)/releases/[id]" />
              <Stack.Screen name="(stack)/podcasts" />
              <Stack.Screen name="(stack)/podcast/[id]" />
              <Stack.Screen name="(stack)/podcast-search" />
              <Stack.Screen name="(stack)/audiobooks" />
              <Stack.Screen name="(stack)/audiobook/[id]" />
              <Stack.Screen name="(stack)/audiobook-upload" />
              <Stack.Screen name="(stack)/settings" />
              <Stack.Screen name="(stack)/wrap-up" />
              <Stack.Screen name="(stack)/not-for-me" />
              <Stack.Screen
                name="(stack)/now-playing"
                options={{ animation: isDesktop ? 'none' : 'slide_from_bottom', presentation: isDesktop ? 'card' : 'fullScreenModal' }}
              />
            </Stack.Protected>
            <Stack.Protected guard={!signedIn}>
              <Stack.Screen name="(auth)/login" />
            </Stack.Protected>
            <Stack.Screen name="privacy" />
          </Stack>
        </AppShell>
      </CollectionActionsProvider>
      {signedIn && <DiscordPresence />}
      {signedIn && <TaskbarControls />}
      {signedIn && <YouTubeLibrarySync />}
      {user !== null && <DownloadSync username={user.username} />}
      <ToastHost />
      <StatusBar style={theme.scheme === 'dark' ? 'light' : 'dark'} />
    </SongActionsProvider>
  )
}
