import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeReleaseStyles } from '@/styles/releaseStyles'
import { Text, View } from 'react-native'

/** Column titles for the desktop release table */
export default function ReleaseTableHeader() {
  const styles = useThemedStyles(makeReleaseStyles)

  return (
    <View style={styles.tableHeader}>
      <Text style={[styles.headerCell, styles.colProtocol]}>SOURCE</Text>
      <Text style={[styles.headerCell, styles.colTitle]}>RELEASE</Text>
      <Text style={[styles.headerCell, styles.colQuality]}>FORMAT</Text>
      <Text style={[styles.headerCell, styles.colSize]}>SIZE</Text>
      <Text style={[styles.headerCell, styles.colTracks]}>TRACKS</Text>
      <Text style={[styles.headerCell, styles.colPeers]}>PEERS</Text>
      <Text style={[styles.headerCell, styles.colAge]}>AGE</Text>
      <View style={styles.colAction} />
    </View>
  )
}
