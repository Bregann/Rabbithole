using Rabbithole.Domain.Enums;

namespace Rabbithole.Domain.DTOs.Requests.Responses
{
    /// <summary>An artist as Lidarr has them: their details and every album its metadata profile allows, with what's on disk</summary>
    public class GetRequestArtistDto
    {
        public required string ForeignArtistId { get; set; }
        public required string Name { get; set; }

        /// <summary>MusicBrainz's note telling artists with the same name apart</summary>
        public string? Disambiguation { get; set; }

        /// <summary>Person, Group, ...</summary>
        public string? ArtistType { get; set; }

        /// <summary>continuing or ended</summary>
        public string? Status { get; set; }

        public string? Overview { get; set; }
        public string[] Genres { get; set; } = [];
        public string? ImageUrl { get; set; }

        /// <summary>A wide picture for the top of the page</summary>
        public string? FanartUrl { get; set; }

        /// <summary>Lidarr monitors the artist. Artists opened in requests start unmonitored</summary>
        public required bool Monitored { get; set; }

        /// <summary>Lidarr monitors the artist and grabs their new releases</summary>
        public required bool MonitoringNewReleases { get; set; }

        /// <summary>The same artist in the library, when there is one</summary>
        public string? LibraryArtistId { get; set; }

        /// <summary>
        /// The artist's page in Lidarr's own web app, for admins only: Lidarr can remove artists and files, which
        /// Rabbithole doesn't let anyone else do
        /// </summary>
        public string? LidarrUrl { get; set; }

        /// <summary>The signed-in user's request for everything by them, when there is one</summary>
        public int? RequestId { get; set; }

        /// <summary>Lidarr has only just added the artist and is still fetching their albums: ask again shortly</summary>
        public required bool Refreshing { get; set; }

        /// <summary>Newest first</summary>
        public RequestArtistAlbumItem[] Albums { get; set; } = [];
    }

    public class RequestArtistAlbumItem
    {
        public required string ForeignAlbumId { get; set; }
        public required string Title { get; set; }

        /// <summary>Album, EP, Single, Broadcast or Other</summary>
        public required string AlbumType { get; set; }

        /// <summary>Live, Compilation, Remix, ...</summary>
        public string[] SecondaryTypes { get; set; } = [];

        public DateTime? ReleaseDate { get; set; }
        public string? CoverUrl { get; set; }

        /// <summary>Tracks Lidarr has files for</summary>
        public required int TrackFileCount { get; set; }

        /// <summary>Tracks on the edition Lidarr monitors; 0 when it doesn't know</summary>
        public required int TrackCount { get; set; }

        public required RequestableAlbumState State { get; set; }

        /// <summary>0 to 1 while downloading, when the download client reports it</summary>
        public double? Progress { get; set; }

        /// <summary>Lidarr is looking for it</summary>
        public required bool Monitored { get; set; }

        /// <summary>The library's copy, when there is one</summary>
        public string? LibraryAlbumId { get; set; }

        /// <summary>The signed-in user's request for it, which opens the release search</summary>
        public int? RequestId { get; set; }

        /// <summary>Someone else in the household has requested it</summary>
        public required bool RequestedBySomeoneElse { get; set; }
    }
}
