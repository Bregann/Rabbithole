// Served by the API itself in production, so same-origin; the Expo dev server talks to the local API
export const apiBaseUrl = __DEV__ ? 'http://localhost:5070' : ''
