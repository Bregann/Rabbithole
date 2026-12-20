using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.DTOs.Shared;

namespace Rabbithole.Domain.Extensions
{
    /// <summary>Turns Navidrome's Subsonic shapes into the items the API returns</summary>
    public static class NavidromeMappingExtensions
    {
        public static SongItem ToSongItem(this NavidromeSong song) => new()
        {
            Id = song.Id,
            Title = song.Title,
            ArtistName = song.Artist ?? "Unknown artist",
            ArtistId = song.ArtistId,
            AlbumName = song.Album ?? "Unknown album",
            AlbumId = song.AlbumId,
            CoverArtId = song.CoverArt,
            ContentType = song.ContentType,
            DurationSeconds = song.Duration,
            TrackNumber = song.Track,
            IsFavourite = song.Starred != null,
            PlayCount = song.PlayCount ?? 0
        };

        public static AlbumSummaryItem ToAlbumSummaryItem(this NavidromeAlbum album) => new()
        {
            Id = album.Id,
            Name = album.Name,
            ArtistName = album.Artist ?? "Unknown artist",
            ArtistId = album.ArtistId,
            CoverArtId = album.CoverArt,
            Year = album.Year,
            SongCount = album.SongCount
        };

        public static ArtistSummaryItem ToArtistSummaryItem(this NavidromeArtist artist) => new()
        {
            Id = artist.Id,
            Name = artist.Name,
            CoverArtId = artist.CoverArt,
            AlbumCount = artist.AlbumCount
        };

        public static PlaylistSummaryItem ToPlaylistSummaryItem(this NavidromePlaylist playlist) => new()
        {
            Id = playlist.Id,
            Name = playlist.Name,
            CoverArtId = playlist.CoverArt,
            SongCount = playlist.SongCount,
            DurationSeconds = playlist.Duration,
            CreatedAt = playlist.Created?.ToUniversalTime()
        };
    }
}
