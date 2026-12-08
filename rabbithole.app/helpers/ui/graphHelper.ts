import { formatCount } from '@/helpers/ui/formatHelper'
import { GetArtistGraphDto, GraphArtistItem } from '@/interfaces/api/discover/GetArtistGraphDto'

export interface GraphPoint {
  artist: GraphArtistItem
  x: number
  y: number
  radius: number
}

const RING_SPREAD = [0, 0.3, 0.46]
const NODE_SIZES = [44, 28, 20]

/**
 * Lays the graph out on two rings round the centre. The second ring keeps each artist near the one that brought it,
 * so links stay short; positions are fractions of the drawing's size, and radii are pixels.
 */
export const layoutGraph = (graph: GetArtistGraphDto, width: number, height: number): GraphPoint[] => {
  const centreX = width / 2
  const centreY = height / 2
  const scale = Math.min(width, height)
  const firstRing = graph.artists.filter((artist) => artist.ring === 1)
  const secondRing = graph.artists.filter((artist) => artist.ring === 2)
  const angles = new Map<number, number>()

  const points: GraphPoint[] = [{ artist: graph.centre, x: centreX, y: centreY, radius: NODE_SIZES[0] }]

  firstRing.forEach((artist, index) => {
    const angle = (index / Math.max(firstRing.length, 1)) * Math.PI * 2 - Math.PI / 2
    angles.set(artist.deezerId, angle)
    points.push({ artist, x: centreX + Math.cos(angle) * scale * RING_SPREAD[1], y: centreY + Math.sin(angle) * scale * RING_SPREAD[1], radius: NODE_SIZES[1] })
  })

  // Children of the same parent fan out either side of it
  const childCounts = new Map<number, number>()
  const step = (Math.PI * 2) / Math.max(firstRing.length, 1) / 3.2

  secondRing.forEach((artist) => {
    const parentId = graph.links.find((link) => link.toId === artist.deezerId && angles.has(link.fromId))?.fromId
    const parentAngle = parentId !== undefined ? angles.get(parentId) ?? 0 : 0
    const childIndex = parentId !== undefined ? childCounts.get(parentId) ?? 0 : 0

    if (parentId !== undefined) {
      childCounts.set(parentId, childIndex + 1)
    }

    const offset = (childIndex - 1) * step
    const angle = parentAngle + offset
    points.push({ artist, x: centreX + Math.cos(angle) * scale * RING_SPREAD[2], y: centreY + Math.sin(angle) * scale * RING_SPREAD[2], radius: NODE_SIZES[2] })
  })

  return points
}

export const fansLabel = (fanCount: number): string => `${formatCount(fanCount)} FANS ON DEEZER`

export const ringLabel = (ring: number): string => (ring === 0 ? 'STARTING POINT' : ring === 1 ? 'RELATED' : 'FURTHER OUT')

/** Artists the library doesn't have come first: they're what the graph is for */
export const graphListOrder = (graph: GetArtistGraphDto): GraphArtistItem[] =>
  [...graph.artists].sort((a, b) => Number(a.libraryArtist !== null) - Number(b.libraryArtist !== null) || a.ring - b.ring || b.fanCount - a.fanCount)
