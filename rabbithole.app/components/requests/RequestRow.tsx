import Button from '@/components/common/Button'
import Cover from '@/components/common/Cover'
import StatusPill from '@/components/requests/StatusPill'
import { shortDate } from '@/helpers/ui/discoverHelper'
import { canChooseRelease, requestStatusLabel, requestStatusTone, requestSubtitle, requestTitle } from '@/helpers/ui/requestHelper'
import { useResponsive } from '@/hooks/ui/useResponsive'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { RequestItem } from '@/interfaces/api/requests/GetRequestsDto'
import { makeRequestStyles } from '@/styles/requestStyles'
import { Text, View } from 'react-native'

interface RequestRowProps {
  request: RequestItem
  onChooseRelease: (_requestId: number) => void
}

/** One of the user's requests: what it is, where it's got to, and a way to pick the release */
export default function RequestRow({ request, onChooseRelease }: RequestRowProps) {
  const styles = useThemedStyles(makeRequestStyles)
  const { isDesktop } = useResponsive()
  const title = requestTitle(request)

  return (
    <View style={styles.row} accessibilityLabel={`${title}, ${requestStatusLabel(request).toLowerCase()}`}>
      <Cover coverArtId={null} imageUrl={request.coverUrl} size={52} radius={request.kind === 'Artist' ? 26 : 4} fallbackIcon={request.kind === 'Artist' ? 'person' : 'disc'} />
      <View style={styles.rowText}>
        <Text style={styles.rowTitle} numberOfLines={1}>{title}</Text>
        <Text style={styles.rowMeta} numberOfLines={1}>{`${requestSubtitle(request)} · ${shortDate(request.requestedAt)}`}</Text>
        <StatusPill label={requestStatusLabel(request)} tone={requestStatusTone(request.status)} />
        {request.status === 'Downloading' && request.progress !== null && (
          <View style={styles.progressTrack}>
            <View style={[styles.progressFill, { width: `${Math.round(request.progress * 100)}%` }]} />
          </View>
        )}
        {request.statusMessage !== null && request.status !== 'Imported' && (
          <Text style={styles.rowMessage} numberOfLines={2}>{request.statusMessage}</Text>
        )}
      </View>
      {canChooseRelease(request) && (
        <Button label={isDesktop ? 'Choose release' : 'Releases'} icon="search" onPress={() => onChooseRelease(request.id)} />
      )}
    </View>
  )
}
