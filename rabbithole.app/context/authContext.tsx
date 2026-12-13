import { authApiClient, isUnreachableError, noAuthApiClient, resetAuthState } from '@/helpers/api/apiClient'
import { clearSavedQueries } from '@/helpers/api/queryPersister'
import { sessionEvents } from '@/helpers/auth/sessionEvents'
import { sessionTransport } from '@/helpers/auth'
import { carLink } from '@/helpers/car'
import { preferenceStorage } from '@/helpers/storage'
import { GetCurrentUserDto } from '@/interfaces/api/auth/GetCurrentUserDto'
import { LoginUserRequest } from '@/interfaces/api/auth/LoginUserRequest'
import { LoginUserResponse } from '@/interfaces/api/auth/LoginUserResponse'
import { useQueryClient } from '@tanstack/react-query'
import { createContext, useContext, useEffect, useMemo, useState } from 'react'

interface AuthContextType {
  user: GetCurrentUserDto | null
  isLoading: boolean
  /** Resolves to an error message to show, or null when signed in */
  login: (_username: string, _password: string) => Promise<string | null>
  logout: () => Promise<void>
}

interface AuthProviderProps {
  children: React.ReactNode
}

const AuthContext = createContext<AuthContextType | undefined>(undefined)

// Who was last signed in, so the app still opens (and plays downloads) when it can't reach the server
const SIGNED_IN_USER_KEY = 'rabbithole_signed_in_user'

const rememberUser = (user: GetCurrentUserDto | null) => preferenceStorage.setItem(SIGNED_IN_USER_KEY, user === null ? '' : JSON.stringify(user))

const rememberedUser = async (): Promise<GetCurrentUserDto | null> => {
  try {
    const saved = await preferenceStorage.getItem(SIGNED_IN_USER_KEY)
    return saved ? JSON.parse(saved) as GetCurrentUserDto : null
  } catch {
    return null
  }
}

/** The signed-in user; with no answer from the server, whoever was signed in last (a rejected session is null) */
const fetchCurrentUser = async (): Promise<GetCurrentUserDto | null> => {
  try {
    const response = await authApiClient.get<GetCurrentUserDto>('/api/Auth/GetCurrentUser')
    const user = response.status === 200 ? response.data : null
    await rememberUser(user)
    return user
  } catch (error) {
    return isUnreachableError(error) ? rememberedUser() : null
  }
}

export function AuthProvider({ children }: AuthProviderProps) {
  const queryClient = useQueryClient()
  const [user, setUser] = useState<GetCurrentUserDto | null>(null)
  const [isLoading, setIsLoading] = useState(true)

  // Restore the session (cookie or stored tokens) once on start
  useEffect(() => {
    fetchCurrentUser().then((currentUser) => {
      setUser(currentUser)
      setIsLoading(false)
    })
  }, [])

  // The API client signals here when a refresh fails, so every screen drops back to sign in
  useEffect(() => sessionEvents.onExpired(() => {
    void rememberUser(null)
    setUser(null)
    queryClient.clear()
    void clearSavedQueries()
  }), [queryClient])

  const value = useMemo<AuthContextType>(() => ({
    user,
    isLoading,
    login: async (username, password) => {
      const request: LoginUserRequest = { username: username.trim(), password, isMobile: sessionTransport.isMobile }

      try {
        const response = await noAuthApiClient.post<LoginUserResponse | { detail?: string }>('/api/Auth/LoginUser', request)

        if (response.status === 429) {
          return 'Too many attempts. Wait a minute and try again'
        }

        if (response.status !== 200) {
          return (response.data as { detail?: string })?.detail ?? 'Wrong username or password'
        }

        await sessionTransport.saveLogin(sessionTransport.isMobile ? response.data as LoginUserResponse : null)
        resetAuthState()

        const currentUser = await fetchCurrentUser()

        if (currentUser === null) {
          return 'Signed in, but your account could not be loaded. Try again'
        }

        setUser(currentUser)
        return null
      } catch {
        return "Can't reach Rabbithole. Check your connection and try again"
      }
    },
    logout: async () => {
      try {
        await authApiClient.post('/api/Auth/DeleteUserSession', await sessionTransport.logoutRequest())
      } catch {
        // Signing out locally still matters if the server can't be reached
      }

      // The car has a sign-in of its own; signing out of the app signs it out too
      await carLink.unlink()
      await sessionTransport.clear()
      await rememberUser(null)
      setUser(null)
      queryClient.clear()
      await clearSavedQueries()
    },
  }), [user, isLoading, queryClient])

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export function useAuth(): AuthContextType {
  const context = useContext(AuthContext)

  if (!context) {
    throw new Error('useAuth must be used within AuthProvider')
  }

  return context
}
