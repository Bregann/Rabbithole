import { defineMain } from '@storybook/react-native-web-vite/node'

// Stories sit next to their component: components/<feature>/<Component>.stories.tsx
export default defineMain({
  stories: ['../components/**/*.stories.tsx'],
  addons: ['@storybook/addon-vitest', '@storybook/addon-a11y', '@storybook/addon-docs'],
  framework: '@storybook/react-native-web-vite',
  core: { disableTelemetry: true },
})
