/** The slowest and fastest spoken-word speeds: Android's player goes no faster than 2× */
export const MIN_SPEED = 0.5
export const MAX_SPEED = 2

/** How far the − and + buttons move the speed */
export const SPEED_STEP = 0.05

/** Speeds offered as one-tap choices, slowest first; any other in range can be typed or stepped to */
export const PRESET_SPEEDS = [0.8, 1, 1.1, 1.2, 1.25, 1.5, 1.75, 2]

/** Rounds to hundredths (so 1.1 + 0.05 is 1.15, not 1.1500000000000001) and keeps it in range */
export const clampSpeed = (speed: number): number =>
  Math.min(MAX_SPEED, Math.max(MIN_SPEED, Math.round(speed * 100) / 100))

/** 1 → "1×", 1.5 → "1.5×", 1.15 → "1.15×" */
export const formatSpeed = (speed: number): string => `${clampSpeed(speed)}×`

export const isValidSpeed = (speed: number): boolean => Number.isFinite(speed) && speed >= MIN_SPEED && speed <= MAX_SPEED

/** The speed typed in a field ("1.1", "1,1", "1.1x", " 1.1× "), or null when it isn't a number in range */
export const parseSpeed = (text: string): number | null => {
  const cleaned = text.trim().replace(/[x×]$/i, '').trim().replace(',', '.')

  if (!/^\d*\.?\d+$/.test(cleaned)) {
    return null
  }

  const speed = Number(cleaned)
  return isValidSpeed(speed) ? clampSpeed(speed) : null
}

/** One step slower (-1) or faster (1), landing on the step grid so 1.12 steps to 1.15 rather than 1.17 */
export const stepSpeed = (speed: number, direction: 1 | -1): number => {
  const steps = speed / SPEED_STEP
  const next = direction === 1 ? Math.floor(steps + 1e-6) + 1 : Math.ceil(steps - 1e-6) - 1
  return clampSpeed(next * SPEED_STEP)
}
