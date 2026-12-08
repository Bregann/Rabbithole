import GraphNode from '@/components/graph/GraphNode'
import { useTheme } from '@/context/themeContext'
import { layoutGraph } from '@/helpers/ui/graphHelper'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { GetArtistGraphDto } from '@/interfaces/api/discover/GetArtistGraphDto'
import { makeGraphStyles } from '@/styles/graphStyles'
import { useState } from 'react'
import { LayoutChangeEvent, Text, View } from 'react-native'
import Svg, { Line } from 'react-native-svg'

export const GRAPH_HEIGHT = 620

interface ArtistGraphCanvasProps {
  graph: GetArtistGraphDto
  selectedId: number | null
  onSelect: (_deezerId: number) => void
}

/** The graph drawn out: links as lines underneath, artists as pictures on top */
export default function ArtistGraphCanvas({ graph, selectedId, onSelect }: ArtistGraphCanvasProps) {
  const styles = useThemedStyles(makeGraphStyles)
  const [width, setWidth] = useState(0)
  const height = GRAPH_HEIGHT
  const points = width > 0 ? layoutGraph(graph, width, height) : []
  const byId = new Map(points.map((point) => [point.artist.deezerId, point]))
  const { theme } = useTheme()

  return (
    <View style={styles.canvas} onLayout={(event: LayoutChangeEvent) => setWidth(event.nativeEvent.layout.width)}>
      {width > 0 && (
        <Svg width={width} height={height} style={styles.linkLayer}>
          {graph.links.map((link) => {
            const from = byId.get(link.fromId)
            const to = byId.get(link.toId)

            if (from === undefined || to === undefined) {
              return null
            }

            const active = selectedId !== null && (link.fromId === selectedId || link.toId === selectedId)
            return (
              <Line
                key={`${link.fromId}-${link.toId}`}
                x1={from.x}
                y1={from.y}
                x2={to.x}
                y2={to.y}
                stroke={active ? theme.colours.accent : theme.colours.borderStrong}
                strokeWidth={active ? 2 : 1}
              />
            )
          })}
        </Svg>
      )}
      {points.map((point) => (
        <GraphNode key={point.artist.deezerId} point={point} selected={point.artist.deezerId === selectedId} onPress={() => onSelect(point.artist.deezerId)} />
      ))}
      <Text style={styles.legend}>DIMMED · ALREADY IN YOUR LIBRARY</Text>
    </View>
  )
}
