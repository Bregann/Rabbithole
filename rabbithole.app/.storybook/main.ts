import { defineMain } from '@storybook/react-native-web-vite/node'
import path from 'node:path'

const mock = (file: string) => path.join(import.meta.dirname, 'mocks', file)

// The app's contexts and the hooks that reach outside a component (the player, the server, downloads, casting, the
// router), swapped for stand-ins that read the story world (world/world.tsx). Everything else is the app's own code
const mockedModules: [string, string][] = [
  ['@/context/playerContext', mock('playerContext.tsx')],
  ['@/context/songActionsContext', mock('songActionsContext.tsx')],
  ['@/context/remoteContext', mock('remoteContext.tsx')],
  ['@/context/deviceSettingsContext', mock('deviceSettingsContext.tsx')],
  ['@/context/authContext', mock('authContext.tsx')],
  ['@/hooks/player/useToggleFavourite', mock('useToggleFavourite.ts')],
  ['@/hooks/player/useCacheStatus', mock('useCacheStatus.ts')],
  ['@/hooks/player/useCast', mock('useCast.ts')],
  ['@/hooks/player/useDiscordPresence', mock('useDiscordPresence.ts')],
  ['@/hooks/downloads/useDownloadedCover', mock('useDownloads.ts')],
  ['@/hooks/downloads/useDownloadStatus', mock('useDownloads.ts')],
  ['@/hooks/downloads/useDownloadSync', mock('useDownloads.ts')],
  ['@/helpers/api/mediaUrls', mock('mediaUrls.ts')],
  ['expo-router', mock('expoRouter.tsx')],
]

const escape = (text: string) => text.replace(/[.*+?^${}()|[\]\\/]/g, '\\$&')

type Alias = { find: string | RegExp, replacement: string }

const toAliasList = (alias: unknown): Alias[] => Array.isArray(alias)
  ? alias as Alias[]
  : Object.entries((alias ?? {}) as Record<string, string>).map(([find, replacement]) => ({ find, replacement }))

// Stories sit next to their component: components/<feature>/<Component>.stories.tsx
export default defineMain({
  stories: ['../components/**/*.stories.tsx'],
  addons: ['@storybook/addon-vitest', '@storybook/addon-a11y', '@storybook/addon-docs'],
  framework: {
    name: '@storybook/react-native-web-vite',
    // Expo's bundler runs the worklets Babel plugin; without it Reanimated's animated styles never update on the web
    options: { pluginReactOptions: { babel: { plugins: ['react-native-worklets/plugin'] } } },
  },
  core: { disableTelemetry: true },
  viteFinal: (config) => ({
    ...config,
    resolve: {
      ...config.resolve,
      alias: [
        ...mockedModules.map(([module, replacement]) => ({ find: new RegExp(`^${escape(module)}$`), replacement })),
        ...toAliasList(config.resolve?.alias),
      ],
    },
  }),
})
