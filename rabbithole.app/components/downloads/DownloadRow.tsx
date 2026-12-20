import { IconName } from '@/components/common/Icon'
import IconButton from '@/components/common/IconButton'
import ListRow from '@/components/media/ListRow'
import { downloadedCoverArtId, downloadedName } from '@/downloads/downloadedCollections'
import { downloadStatusLabel } from '@/helpers/ui/downloadHelper'
import { useDownloadStatus } from '@/hooks/downloads/useDownloadStatus'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { DownloadKind, DownloadedCollection } from '@/interfaces/downloads/DownloadedCollection'
import { MenuAnchor } from '@/interfaces/MenuAnchor'
import { makeDownloadStyles } from '@/styles/downloadStyles'
import { View } from 'react-native'

const downloadIcons: Record<DownloadKind, IconName> = {
  album: 'disc',
  playlist: 'playlists',
  liked: 'heart',
  audiobook: 'book',
  episode: 'podcast',
}

interface DownloadRowProps {
  collection: DownloadedCollection
  onPress: () => void
  /** Omit for liked songs, audiobooks and episodes, which have no menu here */
  onMore?: (_anchor: MenuAnchor | null) => void
  onRemove: () => void
}

/** A download in Library: its cover, name, how far it's got (or its size) and a remove button */
export default function DownloadRow({ collection, onPress, onMore, onRemove }: DownloadRowProps) {
  const styles = useThemedStyles(makeDownloadStyles)
  const status = useDownloadStatus(collection.kind, collection.id)
  const name = downloadedName(collection)

  return (
    <View style={styles.row}>
      <View style={styles.rowMain}>
        <ListRow
          title={name}
          meta={downloadStatusLabel(status, collection.kind)}
          coverArtId={downloadedCoverArtId(collection)}
          fallbackIcon={downloadIcons[collection.kind]}
          onPress={onPress}
          onMore={onMore}
        />
      </View>
      <IconButton icon="trash" label={`Remove download of ${name}`} onPress={onRemove} />
    </View>
  )
}
