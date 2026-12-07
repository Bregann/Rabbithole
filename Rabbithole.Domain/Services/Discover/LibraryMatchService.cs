using Rabbithole.Domain.DTOs.Discover;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Api.Discover;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using System.Text.RegularExpressions;

namespace Rabbithole.Domain.Services.Discover
{
    /// <summary>
    /// Matches by MusicBrainz recording id when the file is tagged with one, otherwise by title and artist through the
    /// shared normalisation. Each song is a Navidrome search for "artist title", then for the title alone in case the
    /// library credits the artist differently.
    /// </summary>
    public partial class LibraryMatchService(INavidromeClient navidromeClient, ICurrentUserHelper currentUserHelper) : ILibraryMatchService
    {
        private const int CandidateCount = 20;

        // A playlist is ~50 songs; a few searches at a time keeps Navidrome responsive for everyone else
        private const int MaxConcurrentSearches = 4;

        public async Task<NavidromeSong?[]> MatchSongs(SongMatchQuery[] queries)
        {
            var credentials = await currentUserHelper.GetCredentials();
            using var gate = new SemaphoreSlim(MaxConcurrentSearches);

            var matches = queries.Select(async query =>
            {
                await gate.WaitAsync();

                try
                {
                    return await MatchSong(credentials, query);
                }
                finally
                {
                    gate.Release();
                }
            });

            return await Task.WhenAll(matches);
        }

        private async Task<NavidromeSong?> MatchSong(NavidromeCredentials credentials, SongMatchQuery query)
        {
            var title = SearchableTitle(query.Title);

            if (title.Length == 0)
            {
                return null;
            }

            var mainArtist = query.ArtistNames.FirstOrDefault() ?? query.ArtistCredit;
            var match = PickMatch(await Search(credentials, $"{mainArtist} {title}"), query);

            return match ?? PickMatch(await Search(credentials, title), query);
        }

        private async Task<NavidromeSong[]> Search(NavidromeCredentials credentials, string text)
        {
            var result = await navidromeClient.Search(credentials, text, 0, 0, CandidateCount);
            return result.Song;
        }

        private static NavidromeSong? PickMatch(NavidromeSong[] candidates, SongMatchQuery query)
        {
            if (!string.IsNullOrEmpty(query.RecordingMbid))
            {
                var exact = candidates.FirstOrDefault(x => string.Equals(x.MusicBrainzId, query.RecordingMbid, StringComparison.OrdinalIgnoreCase));

                if (exact != null)
                {
                    return exact;
                }
            }

            var title = query.Title.NormaliseTitle();
            return candidates.FirstOrDefault(x => x.Title.NormaliseTitle() == title && ArtistMatches(x.Artist, query));
        }

        /// <summary>
        /// The library's artist is the whole credit or one of the credited artists ("Air" for "Air & Beth Hirsch"),
        /// or its own main artist is ("Air feat. Beth Hirsch" for "Air")
        /// </summary>
        private static bool ArtistMatches(string? libraryArtist, SongMatchQuery query)
        {
            if (string.IsNullOrWhiteSpace(libraryArtist))
            {
                return false;
            }

            var library = libraryArtist.NormaliseArtistName();
            var libraryMain = (libraryArtist.SplitArtistCredit().FirstOrDefault() ?? libraryArtist).NormaliseArtistName();

            return query.ArtistNames.Prepend(query.ArtistCredit)
                .Select(x => x.NormaliseArtistName())
                .Any(x => x == library || x == libraryMain);
        }

        /// <summary>The title without "(feat. ...)", "[Live]" or " - 2011 Remaster", which the library's copy may not have</summary>
        private static string SearchableTitle(string title)
        {
            var text = Bracketed().Replace(title, " ");
            var dash = text.IndexOf(" - ", StringComparison.Ordinal);

            return (dash > 0 ? text[..dash] : text).Trim();
        }

        [GeneratedRegex(@"[\(\[][^\)\]]*[\)\]]")]
        private static partial Regex Bracketed();
    }
}
