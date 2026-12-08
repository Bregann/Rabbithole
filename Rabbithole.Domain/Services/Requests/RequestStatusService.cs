using Rabbithole.Domain.Database.Models;
using Rabbithole.Domain.DTOs.Lidarr;
using Rabbithole.Domain.DTOs.Requests;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Api.Requests;
using Rabbithole.Domain.Interfaces.Helpers.Lidarr;

namespace Rabbithole.Domain.Services.Requests
{
    /// <summary>
    /// Works out each request's status from Lidarr: imported once it has every track's file, downloading or failed while
    /// it's in the queue, and otherwise from the album's latest history event (a grab not yet in the queue, a failed
    /// download or import). Anything else is still waiting for a release.
    /// </summary>
    public class RequestStatusService(ILidarrClient lidarrClient) : IRequestStatusService
    {
        private static readonly string[] _failedStates = ["downloadFailed", "downloadFailedPending", "importFailed", "importBlocked"];
        private static readonly string[] _failedEvents = ["downloadFailed", "albumImportIncomplete"];
        private static readonly string[] _importedEvents = ["downloadImported", "trackFileImported"];

        public async Task<Dictionary<int, RequestProgress>> GetProgress(MusicRequest[] requests)
        {
            if (requests.Length == 0)
            {
                return [];
            }

            var albumIds = requests.Select(x => x.LidarrAlbumId).OfType<int>().ToArray();
            var albumsTask = lidarrClient.GetAlbums(albumIds);
            var queueTask = lidarrClient.GetQueue();
            await Task.WhenAll(albumsTask, queueTask);

            var albums = albumsTask.Result.ToDictionary(x => x.Id);
            var queue = queueTask.Result;

            var progress = await Task.WhenAll(requests.Select(async request => (request.Id, Progress: request.Kind == RequestKind.Album
                ? await GetAlbumProgress(request, albums, queue)
                : await GetArtistProgress(request, queue))));

            return progress.ToDictionary(x => x.Id, x => x.Progress);
        }

        private async Task<RequestProgress> GetAlbumProgress(MusicRequest request, Dictionary<int, LidarrAlbum> albums, LidarrQueueRecord[] queue)
        {
            if (request.LidarrAlbumId is not { } albumId || !albums.TryGetValue(albumId, out var album))
            {
                return new RequestProgress { Status = RequestStatus.Failed, Message = "Removed from Lidarr" };
            }

            if (album.IsComplete())
            {
                return new RequestProgress { Status = RequestStatus.Imported };
            }

            var queued = FromQueue(queue.Where(x => x.AlbumId == albumId).ToArray());

            if (queued != null)
            {
                return queued;
            }

            var latest = (await lidarrClient.GetAlbumHistory(album.ArtistId, albumId)).FirstOrDefault();

            return latest?.EventType switch
            {
                "grabbed" => new RequestProgress { Status = RequestStatus.Downloading, Progress = 0, Message = latest.SourceTitle },
                { } type when _failedEvents.Contains(type) => new RequestProgress { Status = RequestStatus.Failed, Message = latest.Data.GetValueOrDefault("message") ?? "The download failed" },
                { } type when _importedEvents.Contains(type) => new RequestProgress { Status = RequestStatus.Imported },
                _ => new RequestProgress { Status = RequestStatus.Requested }
            };
        }

        private async Task<RequestProgress> GetArtistProgress(MusicRequest request, LidarrQueueRecord[] queue)
        {
            var queued = FromQueue(queue.Where(x => x.ArtistId == request.LidarrArtistId).ToArray());

            if (queued != null)
            {
                return queued;
            }

            var artist = await lidarrClient.GetArtist(request.LidarrArtistId);

            if (artist == null)
            {
                return new RequestProgress { Status = RequestStatus.Failed, Message = "Removed from Lidarr" };
            }

            // Their whole discography: in once every monitored track has a file
            var statistics = artist.Statistics;

            if (statistics is { TrackCount: > 0 } && statistics.TrackFileCount >= statistics.TrackCount)
            {
                return new RequestProgress { Status = RequestStatus.Imported };
            }

            return new RequestProgress
            {
                Status = RequestStatus.Requested,
                Message = statistics is { TrackFileCount: > 0, TrackCount: > 0 } ? $"{statistics.TrackFileCount} of {statistics.TrackCount} tracks in so far" : null
            };
        }

        /// <summary>Downloading (with how far along) or failed, from the request's entries in Lidarr's queue; null when there are none</summary>
        private static RequestProgress? FromQueue(LidarrQueueRecord[] records)
        {
            if (records.Length == 0)
            {
                return null;
            }

            var failed = records.FirstOrDefault(x => x.TrackedDownloadStatus == "error" || _failedStates.Contains(x.TrackedDownloadState));

            if (failed != null)
            {
                var message = failed.ErrorMessage ?? failed.StatusMessages.SelectMany(x => x.Messages).FirstOrDefault() ?? "The download failed";
                return new RequestProgress { Status = RequestStatus.Failed, Message = message };
            }

            var size = records.Sum(x => x.Size);
            var left = records.Sum(x => x.Sizeleft);

            return new RequestProgress
            {
                Status = RequestStatus.Downloading,
                Progress = size > 0 ? (double)Math.Clamp((size - left) / size, 0, 1) : null,
                Message = records[0].StatusMessages.SelectMany(x => x.Messages).FirstOrDefault()
            };
        }
    }
}
