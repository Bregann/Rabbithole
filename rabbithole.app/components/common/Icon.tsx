import { ReactNode } from 'react'
import Svg, { Circle, Path, Rect, Text as SvgText } from 'react-native-svg'

export type IconName =
  | 'home' | 'search' | 'discover' | 'library' | 'playlists' | 'settings'
  | 'shuffle' | 'heart' | 'heartOutline' | 'previous' | 'next' | 'play' | 'pause' | 'repeat' | 'repeatOne'
  | 'queue' | 'volume' | 'volumeMute' | 'close' | 'chevronDown' | 'chevronLeft' | 'chevronRight' | 'more' | 'plus' | 'minus'
  | 'trash' | 'edit' | 'check' | 'disc' | 'person' | 'playNext' | 'addToQueue' | 'signOut' | 'arrowUp' | 'arrowDown'
  | 'cast' | 'speaker' | 'tv' | 'phone' | 'radio' | 'lyrics' | 'download' | 'downloaded' | 'graph' | 'refresh' | 'stop'
  | 'devices' | 'laptop' | 'browser'
  | 'block'
  | 'podcast' | 'skipBack' | 'skipForward' | 'link' | 'book'
  | 'eye' | 'eyeOff'

interface IconProps {
  name: IconName
  size?: number
  colour: string
}

// Line icons share one stroke style; filled icons are marked so they take `fill` instead
const filled: IconName[] = ['heart', 'previous', 'next', 'play', 'pause', 'more', 'stop']

const shapes: Record<IconName, ReactNode> = {
  home: <Path d="M3 10.5 12 3l9 7.5V20a1 1 0 0 1-1 1h-5v-6h-6v6H4a1 1 0 0 1-1-1z" />,
  search: <><Circle cx={11} cy={11} r={7} /><Path d="m20 20-3.5-3.5" /></>,
  discover: <><Circle cx={12} cy={12} r={9} /><Path d="m15.5 8.5-2.2 4.8-4.8 2.2 2.2-4.8z" /></>,
  library: <Path d="M4 4v16M9 4v16M14 4.5l6 15" />,
  playlists: <><Path d="M3 6h12M3 12h12M3 18h7" /><Circle cx={18} cy={17} r={3} /><Path d="M21 17V6l-3-1" /></>,
  settings: (
    <>
      <Path d="M4 6h10M18 6h2M4 12h4M12 12h8M4 18h12" />
      <Circle cx={16} cy={6} r={2} /><Circle cx={10} cy={12} r={2} /><Circle cx={18} cy={18} r={2} />
    </>
  ),
  shuffle: <Path d="M16 3h5v5M4 20 21 3M21 16v5h-5M15 15l6 6M4 4l5 5" />,
  radio: <><Circle cx={12} cy={12} r={2} /><Path d="M8.5 15.5a5 5 0 0 1 0-7M15.5 8.5a5 5 0 0 1 0 7M5.6 18.4a9 9 0 0 1 0-12.8M18.4 5.6a9 9 0 0 1 0 12.8" /></>,
  heart: <Path d="M12 20s-7-4.4-9.2-9A5 5 0 0 1 12 6a5 5 0 0 1 9.2 5c-2.2 4.6-9.2 9-9.2 9z" />,
  heartOutline: <Path d="M12 20s-7-4.4-9.2-9A5 5 0 0 1 12 6a5 5 0 0 1 9.2 5c-2.2 4.6-9.2 9-9.2 9z" />,
  previous: <><Path d="M19 5v14L8 12z" /><Rect x={5} y={5} width={2.5} height={14} rx={1} /></>,
  next: <><Path d="M5 5v14l11-7z" /><Rect x={16.5} y={5} width={2.5} height={14} rx={1} /></>,
  play: <Path d="M7 4.6v14.8a1 1 0 0 0 1.5.86l12.2-7.4a1 1 0 0 0 0-1.72L8.5 3.74A1 1 0 0 0 7 4.6z" />,
  pause: <><Rect x={6} y={5} width={4} height={14} rx={1} /><Rect x={14} y={5} width={4} height={14} rx={1} /></>,
  repeat: <Path d="M17 2l4 4-4 4M3 11v-1a4 4 0 0 1 4-4h14M7 22l-4-4 4-4M21 13v1a4 4 0 0 1-4 4H3" />,
  repeatOne: <><Path d="M17 2l4 4-4 4M3 11v-1a4 4 0 0 1 4-4h14M7 22l-4-4 4-4M21 13v1a4 4 0 0 1-4 4H3" /><Path d="M11 10.5 12.5 9.5v5" /></>,
  queue: <Path d="M3 6h18M3 12h18M3 18h11" />,
  volume: <><Path d="M11 5 6 9H2v6h4l5 4z" /><Path d="M15.5 8.5a5 5 0 0 1 0 7" /></>,
  volumeMute: <><Path d="M11 5 6 9H2v6h4l5 4z" /><Path d="M16 9.5l5 5M21 9.5l-5 5" /></>,
  close: <Path d="M6 6l12 12M18 6 6 18" />,
  chevronDown: <Path d="m6 9 6 6 6-6" />,
  chevronLeft: <Path d="m15 6-6 6 6 6" />,
  chevronRight: <Path d="m9 6 6 6-6 6" />,
  more: <><Circle cx={5} cy={12} r={2} /><Circle cx={12} cy={12} r={2} /><Circle cx={19} cy={12} r={2} /></>,
  plus: <Path d="M12 5v14M5 12h14" />,
  minus: <Path d="M5 12h14" />,
  trash: <Path d="M4 7h16M10 11v6M14 11v6M6 7l1 13h10l1-13M9 7V4h6v3" />,
  edit: <Path d="M4 20h4L19.5 8.5a2.1 2.1 0 0 0-4-4L4 16z" />,
  check: <Path d="m5 12.5 4.5 4.5L19 7" />,
  disc: <><Circle cx={12} cy={12} r={9} /><Circle cx={12} cy={12} r={2.5} /></>,
  person: <><Circle cx={12} cy={8} r={4} /><Path d="M4 21a8 8 0 0 1 16 0" /></>,
  playNext: <Path d="M3 6h11M3 12h11M3 18h7M16 14l5 3.5-5 3.5z" />,
  addToQueue: <Path d="M3 6h12M3 12h12M3 18h7M18 14v8M14 18h8" />,
  signOut: <Path d="M14 4h5v16h-5M9.5 8 5.5 12l4 4M5.5 12H16" />,
  arrowUp: <Path d="M12 19V5M5.5 11.5 12 5l6.5 6.5" />,
  arrowDown: <Path d="M12 5v14M18.5 12.5 12 19l-6.5-6.5" />,
  download: <Path d="M12 4v11M7 10.5l5 5 5-5M5 20h14" />,
  downloaded: <><Circle cx={12} cy={12} r={9} /><Path d="M12 7.5v8M8.5 12.5l3.5 3.5 3.5-3.5" /></>,
  cast: <Path d="M2 8V6a2 2 0 0 1 2-2h16a2 2 0 0 1 2 2v12a2 2 0 0 1-2 2h-6M2 12a8 8 0 0 1 8 8M2 16a4 4 0 0 1 4 4M2 20h.01" />,
  speaker: <><Rect x={5} y={2} width={14} height={20} rx={2} /><Circle cx={12} cy={14} r={4} /><Path d="M12 6h.01" /></>,
  tv: <><Rect x={2} y={4} width={20} height={13} rx={2} /><Path d="M8 21h8M12 17v4" /></>,
  phone: <><Rect x={6} y={2} width={12} height={20} rx={2} /><Path d="M11 18h2" /></>,
  lyrics: <Path d="M4 5h16v11H10l-4 4v-4H4zM8 9h8M8 12h5" />,
  devices: <><Rect x={2} y={4} width={13} height={10} rx={1.5} /><Path d="M5 18h7" /><Rect x={17} y={8} width={5} height={12} rx={1} /></>,
  laptop: <><Rect x={4} y={4} width={16} height={11} rx={1.5} /><Path d="M2 19h20" /></>,
  browser: <><Rect x={2} y={4} width={20} height={16} rx={2} /><Path d="M2 9h20M6 6.5h.01M9 6.5h.01" /></>,
  block: <><Circle cx={12} cy={12} r={9} /><Path d="M5.6 5.6l12.8 12.8" /></>,
  graph: <><Circle cx={12} cy={12} r={2.5} /><Circle cx={5} cy={6} r={2} /><Circle cx={19} cy={6} r={2} /><Circle cx={6} cy={19} r={2} /><Circle cx={19} cy={17} r={2} /><Path d="M6.6 7.3 10 10.4M17.4 7.3 14 10.4M7.4 17.6l2.8-3.8M17.2 15.9l-3-2.4" /></>,
  refresh: <Path d="M20 11a8 8 0 1 0-2.3 5.7M20 4v7h-7" />,
  stop: <Rect x={6} y={6} width={12} height={12} rx={1.5} />,
  podcast: <><Circle cx={12} cy={11} r={2} /><Path d="M8.5 14.5a5 5 0 1 1 7 0M5.6 17.4a9 9 0 1 1 12.8 0M12 13v8" /></>,
  skipBack: <Path d="M3 12a9 9 0 1 0 2.6-6.4L3 8M3 3v5h5" />,
  skipForward: <Path d="M21 12a9 9 0 1 1-2.6-6.4L21 8M21 3v5h-5" />,
  book: <Path d="M4 4.5A2.5 2.5 0 0 1 6.5 2H20v17H6.5A2.5 2.5 0 0 0 4 21.5zM4 21.5A2.5 2.5 0 0 1 6.5 19M20 19v3H6.5M9 7h7" />,
  eye: <><Path d="M2 12s3.6-7 10-7 10 7 10 7-3.6 7-10 7S2 12 2 12z" /><Circle cx={12} cy={12} r={3} /></>,
  eyeOff: <Path d="M3 3l18 18M10.6 5.1A10 10 0 0 1 12 5c6.4 0 10 7 10 7a17 17 0 0 1-3.2 4M6.6 6.6A17 17 0 0 0 2 12s3.6 7 10 7a9.7 9.7 0 0 0 5.4-1.6M9.9 9.9a3 3 0 0 0 4.2 4.2" />,
  link: <Path d="M10 13a5 5 0 0 0 7.5.5l3-3a5 5 0 0 0-7-7l-1.7 1.7M14 11a5 5 0 0 0-7.5-.5l-3 3a5 5 0 0 0 7 7l1.7-1.7" />,
}

// The seconds a skip button jumps, drawn inside its arrow
const skipSeconds: Partial<Record<IconName, string>> = { skipBack: '15', skipForward: '30' }

export default function Icon({ name, size = 22, colour }: IconProps) {
  const isFilled = filled.includes(name)

  return (
    <Svg
      width={size}
      height={size}
      viewBox="0 0 24 24"
      fill={isFilled ? colour : 'none'}
      stroke={isFilled ? 'none' : colour}
      strokeWidth={2}
      strokeLinecap="round"
      strokeLinejoin="round"
    >
      {shapes[name]}
      {skipSeconds[name] !== undefined && (
        <SvgText x={12} y={15} fontSize={7.5} fontWeight="700" textAnchor="middle" fill={colour} stroke="none">
          {skipSeconds[name]}
        </SvgText>
      )}
    </Svg>
  )
}
