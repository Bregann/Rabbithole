import Constants from 'expo-constants'

// In development, reach the API on the machine running the Expo dev server
const devHost = Constants.expoConfig?.hostUri?.split(':')[0]

export const apiBaseUrl: string = __DEV__ && devHost
  ? `http://${devHost}:5070`
  : Constants.expoConfig?.extra?.ApiUrl ?? 'https://rabbithole.bregan.me'
