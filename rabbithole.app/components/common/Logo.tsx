import { brandColours } from '@/constants/theme'
import Svg, { Circle, Ellipse, G, Rect } from 'react-native-svg'

interface LogoProps {
  size: number
}

/** "Rabbit in the hole": the approved mark from the design canvas */
export default function Logo({ size }: LogoProps) {
  return (
    <Svg width={size} height={size} viewBox="0 0 32 32" accessibilityLabel="Rabbithole">
      <Circle cx={16} cy={16} r={15} fill={brandColours.rim} />
      <Circle cx={16} cy={17.8} r={11.6} fill={brandColours.wall} />
      <Circle cx={16} cy={19.4} r={8.4} fill={brandColours.depth} />
      <Circle cx={16} cy={20.6} r={5.6} fill={brandColours.hole} />
      <G transform="rotate(-10 14.4 19.5)">
        <Rect x={13.1} y={10.6} width={2.6} height={9.6} rx={1.3} fill={brandColours.rabbit} />
        <Rect x={13.9} y={12.4} width={1} height={5.4} rx={0.5} fill={brandColours.rim} />
      </G>
      <G transform="rotate(10 17.6 19.5)">
        <Rect x={16.3} y={10.6} width={2.6} height={9.6} rx={1.3} fill={brandColours.rabbit} />
        <Rect x={17.1} y={12.4} width={1} height={5.4} rx={0.5} fill={brandColours.rim} />
      </G>
      <Circle cx={16} cy={21.5} r={3.6} fill={brandColours.rabbit} />
      <Circle cx={14.7} cy={21} r={0.5} fill={brandColours.hole} />
      <Circle cx={17.3} cy={21} r={0.5} fill={brandColours.hole} />
      <Ellipse cx={16} cy={22.3} rx={0.55} ry={0.4} fill={brandColours.rim} />
    </Svg>
  )
}
