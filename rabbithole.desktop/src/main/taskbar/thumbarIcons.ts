import { nativeImage, NativeImage } from 'electron'

/**
 * The taskbar buttons' icons, drawn here rather than shipped as image files: plain white shapes on a 32px grid,
 * shown at 16px (scale factor 2 keeps them sharp on high-DPI screens). Same shapes as the app's own icons
 */
const SIZE = 32
/** Each pixel is sampled 4 × 4 times, so edges are smoothed */
const SAMPLES = 4

type Point = [number, number]
type Shape = { kind: 'triangle', points: [Point, Point, Point] } | { kind: 'rect', x: number, y: number, width: number, height: number }

const triangle = (a: Point, b: Point, c: Point): Shape => ({ kind: 'triangle', points: [a, b, c] })
const rect = (x: number, y: number, width: number, height: number): Shape => ({ kind: 'rect', x, y, width, height })

export type ThumbarIconName = 'previous' | 'play' | 'pause' | 'next'

const shapes: Record<ThumbarIconName, Shape[]> = {
  previous: [rect(8, 8, 3, 16), triangle([24, 8], [24, 24], [12, 16])],
  play: [triangle([11, 7], [11, 25], [25, 16])],
  pause: [rect(9, 8, 5, 16), rect(18, 8, 5, 16)],
  next: [triangle([8, 8], [8, 24], [20, 16]), rect(21, 8, 3, 16)],
}

const side = (p: Point, a: Point, b: Point) => (b[0] - a[0]) * (p[1] - a[1]) - (b[1] - a[1]) * (p[0] - a[0])

const contains = (shape: Shape, point: Point): boolean => {
  if (shape.kind === 'rect') {
    return point[0] >= shape.x && point[0] < shape.x + shape.width && point[1] >= shape.y && point[1] < shape.y + shape.height
  }

  const [a, b, c] = shape.points
  const sides = [side(point, a, b), side(point, b, c), side(point, c, a)]
  return sides.every((value) => value >= 0) || sides.every((value) => value <= 0)
}

/** How much of each pixel the shapes cover, 0 to 1, row by row */
export function coverage(icon: ThumbarIconName): number[] {
  const values: number[] = []

  for (let y = 0; y < SIZE; y++) {
    for (let x = 0; x < SIZE; x++) {
      let inside = 0

      for (let sy = 0; sy < SAMPLES; sy++) {
        for (let sx = 0; sx < SAMPLES; sx++) {
          const point: Point = [x + (sx + 0.5) / SAMPLES, y + (sy + 0.5) / SAMPLES]
          inside += shapes[icon].some((shape) => contains(shape, point)) ? 1 : 0
        }
      }

      values.push(inside / (SAMPLES * SAMPLES))
    }
  }

  return values
}

const cache = new Map<ThumbarIconName, NativeImage>()

export function thumbarIcon(icon: ThumbarIconName): NativeImage {
  let image = cache.get(icon)

  if (image === undefined) {
    // White, premultiplied BGRA: every channel is the coverage
    const pixels = Buffer.alloc(SIZE * SIZE * 4)
    coverage(icon).forEach((value, index) => pixels.fill(Math.round(value * 255), index * 4, index * 4 + 4))
    image = nativeImage.createFromBitmap(pixels, { width: SIZE, height: SIZE, scaleFactor: 2 })
    cache.set(icon, image)
  }

  return image
}
