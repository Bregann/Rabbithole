import Constants from 'expo-constants'

// Development builds reach the API on this PC over the LAN, like Orbit.
// (expoConfig.hostUri isn't set in a development build, so it can't be used to find the PC.)
const devApiUrl = 'http://192.168.1.248:5070'

export const apiBaseUrl: string = __DEV__
  ? devApiUrl
  : Constants.expoConfig?.extra?.ApiUrl ?? 'https://rabbithole.bregan.me'
