import { pluralise } from '@/helpers/ui/formatHelper'
import { RecentlyPlayedItem } from '@/interfaces/api/home/GetHomeDto'
import { AlbumSummaryItem } from '@/interfaces/api/shared/AlbumSummaryItem'
import { ArtistSummaryItem } from '@/interfaces/api/shared/ArtistSummaryItem'
import { PlaylistSummaryItem } from '@/interfaces/api/shared/PlaylistSummaryItem'
import { DownloadedCollection } from '@/interfaces/downloads/DownloadedCollection'
import { CollectionRef } from '@/interfaces/CollectionRef'
import { MenuAnchor } from '@/interfaces/MenuAnchor'

// Turn a summary item into the target for its right-click / long-press actions

export const albumRef = (album: AlbumSummaryItem, anchor: MenuAnchor | null): CollectionRef => ({
  kind: 'album',
  id: album.id,
  name: album.name,
  subtitle: album.artistName,
  coverArtId: album.coverArtId,
  artistId: album.artistId,
  anchor,
})

export const playlistRef = (playlist: PlaylistSummaryItem, anchor: MenuAnchor | null): CollectionRef => ({
  kind: 'playlist',
  id: playlist.id,
  name: playlist.name,
  subtitle: pluralise(playlist.songCount, 'song').toLowerCase(),
  coverArtId: playlist.coverArtId,
  anchor,
})

export const artistRef = (artist: ArtistSummaryItem, anchor: MenuAnchor | null): CollectionRef => ({
  kind: 'artist',
  id: artist.id,
  name: artist.name,
  subtitle: pluralise(artist.albumCount, 'album').toLowerCase(),
  coverArtId: artist.coverArtId,
  anchor,
})

/** An album, playlist or artist from Home's "Recently played"; null for a radio or a song, which have no collection actions */
export const recentlyPlayedRef = (item: RecentlyPlayedItem, anchor: MenuAnchor | null): CollectionRef | null => {
  const kinds = { Album: 'album', Playlist: 'playlist', Artist: 'artist' } as const

  if (item.kind !== 'Album' && item.kind !== 'Playlist' && item.kind !== 'Artist') {
    return null
  }

  return { kind: kinds[item.kind], id: item.id, name: item.name, subtitle: item.subtitle, coverArtId: item.coverArtId, anchor }
}

/** A downloaded album or playlist, from Library's downloads (liked songs have no menu) */
export const downloadedRef = (collection: DownloadedCollection, anchor: MenuAnchor | null): CollectionRef | null => {
  switch (collection.kind) {
    case 'album':
      return {
        kind: 'album',
        id: collection.id,
        name: collection.album.name,
        subtitle: collection.album.artistName,
        coverArtId: collection.album.coverArtId,
        artistId: collection.album.artistId,
        anchor,
      }
    case 'playlist':
      return {
        kind: 'playlist',
        id: collection.id,
        name: collection.playlist.name,
        subtitle: pluralise(collection.playlist.songCount, 'song').toLowerCase(),
        coverArtId: collection.playlist.coverArtId,
        anchor,
      }
    case 'liked':
    case 'audiobook':
    case 'episode':
      return null
  }
}
