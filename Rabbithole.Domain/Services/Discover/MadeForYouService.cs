using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.DTOs.Discover.Responses;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Api.Discover;
using Rabbithole.Domain.Interfaces.Api.Feedback;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.ListenBrainz;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Services.Discover
{
    /// <summary>A ListenBrainz playlist with each track matched to the library, minus anything the user marked "Not for me"</summary>
    public class MadeForYouService(
        AppDbContext context,
        IListenBrainzClient listenBrainzClient,
        ILibraryMatchService libraryMatchService,
        IBlocklistService blocklistService,
        ICurrentUserHelper currentUserHelper) : IMadeForYouService
    {
        public async Task<Result<GetMadeForYouPlaylistDto>> GetMadeForYouPlaylist(string playlistId)
        {
            // ListenBrainz playlist ids are MBIDs; anything else can't be one, so don't send it on
            if (!Guid.TryParse(playlistId, out _))
            {
                return Result.NotFoundFail<GetMadeForYouPlaylistDto>("Playlist not found");
            }

            var userId = currentUserHelper.UserId;
            var username = await context.Users.Where(x => x.Id == userId).Select(x => x.ListenBrainzUsername).FirstOrDefaultAsync();

            if (username == null)
            {
                return Result.Fail<GetMadeForYouPlaylistDto>("Link your ListenBrainz account in Settings first");
            }

            var playlist = await listenBrainzClient.GetPlaylist(playlistId);

            // Only the user's own generated playlists: Discover isn't a way to browse other people's
            if (playlist == null || !string.Equals(playlist.GetCreatedFor(), username, StringComparison.OrdinalIgnoreCase))
            {
                return Result.NotFoundFail<GetMadeForYouPlaylistDto>("Playlist not found");
            }

            var matches = await libraryMatchService.MatchSongs([.. playlist.Track.Select(x => x.ToSongMatchQuery())]);
            var blocklist = await blocklistService.GetBlocklist();
            var summary = playlist.ToMadeForYouPlaylistItem();

            return Result.Ok(new GetMadeForYouPlaylistDto
            {
                Id = summary.Id,
                Name = summary.Name,
                Kind = summary.Kind,
                Description = summary.Description,
                CreatedAt = summary.CreatedAt,
                Songs = [.. playlist.Track
                    .Select((track, index) => (Track: track, Match: matches[index]))
                    .Where(x => x.Match != null ? !blocklist.IsBlocked(x.Match) : !blocklist.IsSongBlocked(x.Track.Creator, x.Track.Title))
                    .Select(x => new MadeForYouSongItem
                    {
                        Title = x.Track.Title,
                        ArtistName = x.Track.Creator,
                        AlbumName = x.Track.Album,
                        DurationSeconds = x.Track.Duration is { } duration ? (int)Math.Round(duration / 1000) : null,
                        CoverUrl = x.Track.GetCoverUrl(),
                        LibrarySong = x.Match?.ToSongItem()
                    })]
            });
        }
    }
}
