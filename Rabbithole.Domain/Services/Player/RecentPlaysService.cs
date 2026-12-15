using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.Database.Models;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.DTOs.Player;
using Rabbithole.Domain.DTOs.Player.Requests;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Api.Player;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Services.Player
{
    /// <summary>
    /// Records what the user starts playing for Home's "Recently played": the album, playlist, artist or radio, or the song
    /// when it was played on its own. Playing something again moves it to the front
    /// </summary>
    public class RecentPlaysService(AppDbContext context, INavidromeClient navidromeClient, ICurrentUserHelper currentUserHelper) : IRecentPlaysService
    {
        /// <summary>Home shows 20; a few more are kept so it stays full when some have left the library</summary>
        private const int KeptPerUser = 50;

        public async Task<Result> RecordPlay(RecordPlayRequest request)
        {
            var credentials = await currentUserHelper.GetCredentials();
            var played = await Describe(credentials, request.Kind, request.Id);

            if (played == null)
            {
                return Result.NotFoundFail($"{request.Kind} not found");
            }

            var name = played.Name.Truncate(512);
            var subtitle = played.Subtitle.Truncate(512);

            var userId = currentUserHelper.UserId;
            var now = DateTime.UtcNow;

            var updated = await context.RecentPlays
                .Where(x => x.UserId == userId && x.Kind == request.Kind && x.ItemId == request.Id)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.Name, name)
                    .SetProperty(x => x.Subtitle, subtitle)
                    .SetProperty(x => x.Meta, played.Meta)
                    .SetProperty(x => x.CoverArtId, played.CoverArtId)
                    .SetProperty(x => x.PlayedAt, now));

            if (updated == 0)
            {
                context.RecentPlays.Add(new RecentPlay
                {
                    UserId = userId,
                    Kind = request.Kind,
                    ItemId = request.Id,
                    Name = name,
                    Subtitle = subtitle,
                    Meta = played.Meta,
                    CoverArtId = played.CoverArtId,
                    PlayedAt = now
                });

                await context.SaveChangesAsync();
            }

            await context.RecentPlays
                .Where(x => x.UserId == userId)
                .OrderByDescending(x => x.PlayedAt)
                .Skip(KeptPerUser)
                .ExecuteDeleteAsync();

            return Result.Ok();
        }

        /// <summary>The name, subtitle and cover to show, from Navidrome. Null when it isn't in the library</summary>
        private async Task<RecentPlayDetails?> Describe(NavidromeCredentials credentials, RecentlyPlayedKind kind, string id)
        {
            switch (kind)
            {
                case RecentlyPlayedKind.Album:
                    var album = await navidromeClient.GetAlbum(credentials, id);
                    return album == null ? null : new RecentPlayDetails(album.Name, album.Artist ?? "Unknown artist", album.Year?.ToString(), album.CoverArt);

                case RecentlyPlayedKind.Playlist:
                    var playlist = await navidromeClient.GetPlaylist(credentials, id);
                    return playlist == null ? null : new RecentPlayDetails(playlist.Name, "Playlist", playlist.SongCount.ToString(), playlist.CoverArt);

                case RecentlyPlayedKind.Artist:
                    var artist = await navidromeClient.GetArtist(credentials, id);
                    return artist == null ? null : new RecentPlayDetails(artist.Name, "Artist", null, artist.CoverArt);

                case RecentlyPlayedKind.Song:
                    var song = await navidromeClient.GetSong(credentials, id);
                    return song == null ? null : new RecentPlayDetails(song.Title, song.Artist ?? "Unknown artist", null, song.CoverArt);

                case RecentlyPlayedKind.Radio:
                    var seed = await DescribeRadioSeed(credentials, id);
                    return seed == null ? null : seed with { Name = $"{seed.Name} radio", Subtitle = "Radio" };

                default:
                    return null;
            }
        }

        /// <summary>A radio is recorded by what it was started from: "song:{id}", "album:{id}" or "artist:{id}"</summary>
        private async Task<RecentPlayDetails?> DescribeRadioSeed(NavidromeCredentials credentials, string seed)
        {
            var separator = seed.IndexOf(':');

            if (separator <= 0 || separator == seed.Length - 1)
            {
                return null;
            }

            var seedId = seed[(separator + 1)..];

            return seed[..separator] switch
            {
                "song" => await Describe(credentials, RecentlyPlayedKind.Song, seedId),
                "album" => await Describe(credentials, RecentlyPlayedKind.Album, seedId),
                "artist" => await Describe(credentials, RecentlyPlayedKind.Artist, seedId),
                _ => null
            };
        }
    }
}
