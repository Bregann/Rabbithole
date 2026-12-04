/** mulberry32: a seeded generator, so the reducer stays pure (the seed comes with the action) */
const seededRandom = (seed: number) => {
  let state = seed >>> 0

  return () => {
    state = (state + 0x6d2b79f5) >>> 0
    let t = state
    t = Math.imul(t ^ (t >>> 15), t | 1)
    t ^= t + Math.imul(t ^ (t >>> 7), t | 61)
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296
  }
}

/** Fisher–Yates with a seed */
export const shuffleWithSeed = <T>(items: T[], seed: number): T[] => {
  const random = seededRandom(seed)
  const result = [...items]

  for (let i = result.length - 1; i > 0; i--) {
    const j = Math.floor(random() * (i + 1))
    ;[result[i], result[j]] = [result[j], result[i]]
  }

  return result
}

export const newShuffleSeed = (): number => Math.floor(Math.random() * 4294967296)
