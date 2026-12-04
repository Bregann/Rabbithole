// Everyone is "Bestie" on the home screen, whatever their Navidrome username
const GREETING_NAME = 'Bestie'

const partOfDay = (hour: number): string => {
  if (hour < 5) {
    return 'Night'
  }

  if (hour < 12) {
    return 'Morning'
  }

  return hour < 18 ? 'Afternoon' : 'Evening'
}

export const getGreeting = (date: Date = new Date()): string => `${partOfDay(date.getHours())}, ${GREETING_NAME}`

/** The letter shown in the account badge */
export const getInitial = (username: string): string => username.trim().charAt(0).toUpperCase() || '?'
