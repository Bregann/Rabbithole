import { describe, expect, it } from 'vitest'
import { clampSpeed, formatSpeed, MAX_SPEED, MIN_SPEED, parseSpeed, stepSpeed } from '@/helpers/ui/speedHelper'

describe('parseSpeed', () => {
  it.each([
    ['1.1', 1.1],
    ['1,1', 1.1],
    ['1.1x', 1.1],
    [' 1.15× ', 1.15],
    ['.75', 0.75],
    ['2', 2],
    ['1.333', 1.33],
  ])('reads %j as %d', (text, speed) => {
    expect(parseSpeed(text)).toBe(speed)
  })

  it.each(['', 'fast', '0.4', '2.5', '-1', '1.2.3', '1e1'])('turns %j down', (text) => {
    expect(parseSpeed(text)).toBeNull()
  })
})

describe('stepSpeed', () => {
  it('moves by 0.05 without floating point crumbs', () => {
    expect(stepSpeed(1.1, 1)).toBe(1.15)
    expect(stepSpeed(1.1, -1)).toBe(1.05)
  })

  it('lands on the step grid from a typed speed', () => {
    expect(stepSpeed(1.12, 1)).toBe(1.15)
    expect(stepSpeed(1.12, -1)).toBe(1.1)
  })

  it('stays in range', () => {
    expect(stepSpeed(MAX_SPEED, 1)).toBe(MAX_SPEED)
    expect(stepSpeed(MIN_SPEED, -1)).toBe(MIN_SPEED)
  })
})

describe('formatSpeed', () => {
  it('shows only the decimals it needs', () => {
    expect(formatSpeed(1)).toBe('1×')
    expect(formatSpeed(1.5)).toBe('1.5×')
    expect(formatSpeed(1.15)).toBe('1.15×')
    expect(formatSpeed(clampSpeed(1.1 + 0.05))).toBe('1.15×')
  })
})
