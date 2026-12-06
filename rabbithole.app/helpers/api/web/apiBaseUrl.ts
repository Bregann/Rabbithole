import Constants from 'expo-constants'

/**
 * The API has its own address (rabbitholeapi.bregan.me), apart from the web app's (rabbithole.bregan.me), and allows
 * the web app's origin with cookies (the WebAppUrl setting). The Expo dev server talks to the local API.
 */
export const apiBaseUrl: string = __DEV__
  ? 'http://localhost:5070'
  : Constants.expoConfig?.extra?.ApiUrl ?? 'https://rabbitholeapi.bregan.me'
