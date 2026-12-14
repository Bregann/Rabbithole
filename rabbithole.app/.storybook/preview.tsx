import { AccentName, ThemeName, accentLabels, defaultAccentName, defaultThemeName, themePalettes } from '@/constants/theme'
import addonA11y from '@storybook/addon-a11y'
import addonDocs from '@storybook/addon-docs'
import { definePreview } from '@storybook/react-native-web-vite'
import { GestureHandlerRootView } from 'react-native-gesture-handler'
import StoryTheme from './StoryTheme'
import { StoryWorldOverrides, WorldProvider, clearWorldActions, mergeWorld } from './world/world'

const themeItems = (Object.keys(themePalettes) as ThemeName[]).map((name) => ({ value: name, title: themePalettes[name].label }))
const accentItems = (Object.keys(accentLabels) as AccentName[]).map((name) => ({ value: name, title: accentLabels[name] }))

export default definePreview({
  addons: [addonDocs(), addonA11y()],
  // Each component also gets a docs page with all its stories and props on one page
  tags: ['autodocs'],
  // The theme and accent menus in the toolbar; every story is shown in the chosen pair
  globalTypes: {
    theme: { description: 'Theme', toolbar: { icon: 'paintbrush', items: themeItems, dynamicTitle: true } },
    accent: { description: 'Accent', toolbar: { icon: 'circle', items: accentItems, dynamicTitle: true } },
  },
  initialGlobals: { theme: defaultThemeName, accent: defaultAccentName },
  beforeEach: () => {
    clearWorldActions()
  },
  decorators: [
    (Story, { globals, parameters }) => (
      <GestureHandlerRootView style={{ flex: 1 }}>
        <WorldProvider world={mergeWorld(parameters.world as StoryWorldOverrides | undefined)}>
          <StoryTheme themeName={globals.theme as ThemeName} accentName={globals.accent as AccentName}>
            <Story />
          </StoryTheme>
        </WorldProvider>
      </GestureHandlerRootView>
    ),
  ],
  parameters: {
    layout: 'fullscreen',
    // A story fails its test when it has an accessibility problem, not just a warning in the panel
    a11y: { test: 'error' },
    // Tests run at 1200 × 900, the desktop layout. A story picks the phone layout with globals: { viewport: { value: 'phone' } }
    viewport: {
      options: {
        phone: { name: 'Phone', styles: { width: '412px', height: '915px' }, type: 'mobile' },
        desktop: { name: 'Desktop', styles: { width: '1200px', height: '900px' }, type: 'desktop' },
      },
    },
  },
})
