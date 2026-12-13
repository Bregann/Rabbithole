using Microsoft.Extensions.Caching.Memory;
using Rabbithole.Domain.DTOs.Deezer;
using Rabbithole.Domain.DTOs.Discover.Responses;
using Rabbithole.Domain.DTOs.Shared;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Api.Discover;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.Deezer;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Services.Discover
{
    /// <summary>
    /// The Rabbithole graph: an artist, the artists Deezer's listeners also like, and theirs in turn. Each graph takes a
    /// handful of Deezer calls (it allows about 50 every 5 seconds), so the Deezer part is kept for a few hours and only
    /// the library marks are worked out per request.
    /// </summary>
    public class ArtistGraphService(
        IDeezerClient deezerClient,
        INavidromeClient navidromeClient,
        ICurrentUserHelper currentUserHelper,
        IMemoryCache memoryCache) : IArtistGraphService
    {
        private const int RelatedCount = 12;
        private const int SecondRingParents = 6;
        private const int SecondRingCandidates = 8;
        private const int SecondRingPerParent = 3;

        private static readonly TimeSpan _cacheFor = TimeSpan.FromHours(6);

        public async Task<Result<GetArtistGraphDto>> GetArtistGraph(string? artistName, long? deezerArtistId)
        {
            if (!deezerClient.IsConfigured)
            {
                return Result.Fail<GetArtistGraphDto>("The artist graph isn't set up on this server");
            }

            if (deezerArtistId == null && string.IsNullOrWhiteSpace(artistName))
            {
                return Result.Fail<GetArtistGraphDto>("Choose an artist to start from");
            }

            var centre = deezerArtistId is { } id ? await deezerClient.GetArtist(id) : await FindArtist(artistName!);

            if (centre == null)
            {
                return Result.NotFoundFail<GetArtistGraphDto>(deezerArtistId != null ? "Artist not found" : $"Deezer doesn't know {artistName!.Trim()}");
            }

            var graph = await memoryCache.GetOrCreateAsync($"deezer-graph:{centre.Id}", async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = _cacheFor;
                return await BuildGraph(centre);
            }) ?? await BuildGraph(centre);

            var credentials = await currentUserHelper.GetCredentials();
            var library = (await navidromeClient.GetArtists(credentials))
                .GroupBy(x => x.Name.NormaliseArtistName())
                .ToDictionary(x => x.Key, x => x.First().ToArtistSummaryItem());

            return Result.Ok(new GetArtistGraphDto
            {
                Centre = WithLibrary(graph.Centre, library),
                Artists = [.. graph.Artists.Select(x => WithLibrary(x, library))],
                Links = graph.Links
            });
        }

        /// <summary>The search result with the same name, else Deezer's best match</summary>
        private async Task<DeezerArtist?> FindArtist(string name)
        {
            var results = await deezerClient.SearchArtists(name.Trim(), 10);
            var wanted = name.NormaliseArtistName();

            return results.FirstOrDefault(x => x.Name.NormaliseArtistName() == wanted) ?? results.FirstOrDefault();
        }

        /// <summary>The graph from Deezer alone, with no library marks, so it can be shared between people</summary>
        private async Task<GetArtistGraphDto> BuildGraph(DeezerArtist centre)
        {
            var related = (await deezerClient.GetRelatedArtists(centre.Id, RelatedCount) ?? []).Where(x => x.Id != centre.Id).ToArray();
            var parents = related.Take(SecondRingParents).ToArray();
            var theirs = await Task.WhenAll(parents.Select(x => deezerClient.GetRelatedArtists(x.Id, SecondRingCandidates)));

            var seen = related.Select(x => x.Id).Append(centre.Id).ToHashSet();
            var ringOneIds = related.Select(x => x.Id).ToHashSet();
            var secondRing = new List<GraphArtistItem>();
            var links = related.Select(x => new GraphLinkItem { FromId = centre.Id, ToId = x.Id }).ToList();

            for (var i = 0; i < parents.Length; i++)
            {
                var candidates = theirs[i] ?? [];

                // Two related artists who like each other are linked too, so the graph isn't only spokes
                foreach (var neighbour in candidates.Where(x => ringOneIds.Contains(x.Id) && x.Id != parents[i].Id))
                {
                    if (!links.Any(x => (x.FromId == parents[i].Id && x.ToId == neighbour.Id) || (x.FromId == neighbour.Id && x.ToId == parents[i].Id)))
                    {
                        links.Add(new GraphLinkItem { FromId = parents[i].Id, ToId = neighbour.Id });
                    }
                }

                foreach (var artist in candidates.Where(x => !seen.Contains(x.Id)).Take(SecondRingPerParent))
                {
                    seen.Add(artist.Id);
                    secondRing.Add(ToItem(artist, 2));
                    links.Add(new GraphLinkItem { FromId = parents[i].Id, ToId = artist.Id });
                }
            }

            return new GetArtistGraphDto
            {
                Centre = ToItem(centre, 0),
                Artists = [.. related.Select(x => ToItem(x, 1)), .. secondRing],
                Links = [.. links]
            };
        }

        private static GraphArtistItem ToItem(DeezerArtist artist, int ring) => new()
        {
            DeezerId = artist.Id,
            Name = artist.Name,
            PictureUrl = artist.PictureMedium ?? artist.PictureBig,
            FanCount = artist.NbFan,
            Ring = ring
        };

        private static GraphArtistItem WithLibrary(GraphArtistItem artist, Dictionary<string, ArtistSummaryItem> library) => new()
        {
            DeezerId = artist.DeezerId,
            Name = artist.Name,
            PictureUrl = artist.PictureUrl,
            FanCount = artist.FanCount,
            Ring = artist.Ring,
            LibraryArtist = library.GetValueOrDefault(artist.Name.NormaliseArtistName())
        };
    }
}
