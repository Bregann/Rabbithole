/** 2431 → "2,431" */
export const formatCount = (count: number): string => count.toLocaleString('en-GB')

/** (1, 'SONG') → "1 SONG", (12, 'SONG') → "12 SONGS" */
export const pluralise = (count: number, noun: string): string => `${formatCount(count)} ${noun}${count === 1 ? '' : 'S'}`
