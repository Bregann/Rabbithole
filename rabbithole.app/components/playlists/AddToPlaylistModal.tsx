import Button from '@/components/common/Button'
import Cover from '@/components/common/Cover'
import ModalSheet from '@/components/modals/ModalSheet'
import TextField from '@/components/common/TextField'
import { useTheme } from '@/context/themeContext'
import { playlistMeta } from '@/helpers/ui/libraryHelper'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { PlaylistSummaryItem } from '@/interfaces/api/shared/PlaylistSummaryItem'
import { makeCommonStyles } from '@/styles/commonStyles'
import { useState } from 'react'
import { ActivityIndicator, Pressable, ScrollView, Text, View } from 'react-native'

interface AddToPlaylistModalProps {
  songCount: number
  playlists: PlaylistSummaryItem[] | undefined
  busy: boolean
  onPick: (_playlistId: string) => void
  onCreate: (_name: string) => void
  onClose: () => void
}

export default function AddToPlaylistModal({ songCount, playlists, busy, onPick, onCreate, onClose }: AddToPlaylistModalProps) {
  const styles = useThemedStyles(makeCommonStyles)
  const { theme } = useTheme()
  const [newName, setNewName] = useState('')
  const trimmed = newName.trim()

  const title = songCount === 1 ? 'Add to playlist' : `Add ${songCount} songs to a playlist`

  return (
    <ModalSheet visible label={title} onClose={onClose}>
      <Text style={styles.modalTitle}>{title}</Text>
      {playlists === undefined
        ? <ActivityIndicator color={theme.colours.accent} accessibilityLabel="Loading playlists" />
        : (
          <ScrollView style={{ maxHeight: 280 }}>
            {playlists.map((playlist) => (
              <Pressable
                key={playlist.id}
                onPress={() => onPick(playlist.id)}
                disabled={busy}
                accessibilityRole="button"
                style={({ pressed }) => [styles.listRow, pressed && styles.trackRowPressed]}
              >
                <Cover coverArtId={playlist.coverArtId} size={44} radius={3} fallbackIcon="playlists" />
                <View style={styles.listRowText}>
                  <Text style={styles.listRowTitle} numberOfLines={1}>{playlist.name}</Text>
                  <Text style={styles.listRowMeta}>{playlistMeta(playlist)}</Text>
                </View>
              </Pressable>
            ))}
          </ScrollView>
        )}
      <TextField
        label="Or start a new one"
        placeholder="Playlist name"
        value={newName}
        onChangeText={setNewName}
        onSubmitEditing={() => trimmed !== '' && onCreate(trimmed)}
      />
      <View style={styles.modalActions}>
        <Button label="Cancel" onPress={onClose} />
        <Button label="Create" variant="primary" icon="plus" onPress={() => onCreate(trimmed)} disabled={trimmed === ''} loading={busy} />
      </View>
    </ModalSheet>
  )
}
