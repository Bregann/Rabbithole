import { useWorld, worldActions } from '../world/world'

// Stands in for '@/context/authContext'
export function AuthProvider({ children }: { children: React.ReactNode }) {
  return children
}

export function useAuth() {
  return { user: useWorld().user, isLoading: false, ...worldActions.auth }
}
