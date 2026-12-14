import { useWorld, worldActions } from '../world/world'

// Stands in for 'expo-router': there's no navigator in Storybook, so moving around is a spy and the route is the story world's
export const router = worldActions.router

export const useRouter = () => worldActions.router

export const usePathname = () => useWorld().route.pathname

export const useGlobalSearchParams = () => useWorld().route.params

export const useLocalSearchParams = () => useWorld().route.params

export const useSegments = () => useWorld().route.pathname.split('/').filter((part) => part !== '')

export function Link({ children }: { children: React.ReactNode }) {
  return children
}
