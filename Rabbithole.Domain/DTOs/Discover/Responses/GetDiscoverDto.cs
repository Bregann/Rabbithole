using Rabbithole.Domain.DTOs.Shared;

namespace Rabbithole.Domain.DTOs.Discover.Responses
{
    public class GetDiscoverDto
    {
        /// <summary>Null until the user links ListenBrainz in Settings; the lists are empty then</summary>
        public string? ListenBrainzUsername { get; set; }

        /// <summary>The newest of each kind of playlist ListenBrainz generates for the user, Weekly Exploration first</summary>
        public MadeForYouPlaylistItem[] MadeForYou { get; set; } = [];

        /// <summary>The user's most played artists this month, wherever they listened</summary>
        public TopArtistItem[] TopArtists { get; set; } = [];
    }

    public class MadeForYouPlaylistItem
    {
        public required string Id { get; set; }

        /// <summary>The playlist's name without "for {user}, week of ...", e.g. "Weekly Exploration"</summary>
        public required string Name { get; set; }

        /// <summary>Which generator made it (weekly-exploration, weekly-jams, daily-jams, ...), for the app's colours and icons</summary>
        public required string Kind { get; set; }

        public string? Description { get; set; }
        public required DateTime CreatedAt { get; set; }
    }

    public class TopArtistItem
    {
        public required string Name { get; set; }
        public required int ListenCount { get; set; }

        /// <summary>The same artist in the library, when there is one</summary>
        public ArtistSummaryItem? LibraryArtist { get; set; }
    }
}
