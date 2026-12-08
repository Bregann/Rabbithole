using Rabbithole.Domain.DTOs.Lidarr;
using Rabbithole.Domain.DTOs.Requests;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Helpers.Requests;

namespace Rabbithole.Tests.Helpers.Requests
{
    [TestFixture]
    public class ReleaseScoringHelperTests
    {
        // A ten-track album lasting 40 minutes
        private static readonly ReleaseExpectation _album = new() { TrackCount = 10, DurationSeconds = 2400 };

        private ReleaseScoringHelper _helper = null!;

        [SetUp]
        public void SetUp()
        {
            _helper = new ReleaseScoringHelper();
        }

        private static LidarrRelease Release(string guid, string quality, int kbps, string protocol = "TorrentDownloadProtocol", string indexer = "Lantern",
            string? title = null, int? seeders = 20, string[]? rejections = null, int seconds = 2400)
        {
            return new LidarrRelease
            {
                Guid = guid,
                IndexerId = 1,
                Indexer = indexer,
                Protocol = protocol,
                Title = title ?? $"Artist - Album [{quality}]",
                Size = (long)seconds * kbps * 1000 / 8,
                Quality = new LidarrQualityModel { Quality = new LidarrQuality { Name = quality } },
                Seeders = protocol == "TorrentDownloadProtocol" ? seeders : null,
                Rejected = rejections is { Length: > 0 },
                Rejections = rejections ?? []
            };
        }

        private static LidarrRelease Soulseek(string guid, string quality, int kbps, string? title = null)
        {
            return Release(guid, quality, kbps, "SoulseekDownloadProtocol", "Slskd", title, seeders: null);
        }

        [Test]
        public void Rank_WhenTrackCountMatches_ShouldRankItAboveAWrongTrackCount()
        {
            // Arrange
            var releases = new[]
            {
                Release("wrong", "FLAC", 900, title: "Artist - Album [FLAC] [14 tracks]"),
                Release("right", "FLAC", 900, title: "Artist - Album [FLAC] [10 tracks]")
            };

            // Act
            var result = _helper.Rank(releases, _album, soulseekAvailable: true);

            // Assert
            Assert.That(result.Select(x => x.Release.Guid), Is.EqualTo(new[] { "right", "wrong" }));
            Assert.That(result[0].TrackCount, Is.EqualTo(10));
            Assert.That(result[1].TrackCount, Is.EqualTo(14));
        }

        [Test]
        public void Rank_WhenFlacIsTooSmallForItsLength_ShouldMarkItSuspiciouslySmallAndRankItLower()
        {
            // Arrange
            var releases = new[] { Release("transcode", "FLAC", 250), Release("real", "FLAC", 950) };

            // Act
            var result = _helper.Rank(releases, _album, soulseekAvailable: true);

            // Assert
            Assert.That(result[0].Release.Guid, Is.EqualTo("real"));
            Assert.That(result[0].SizeVerdict, Is.EqualTo(ReleaseSizeVerdict.Expected));
            Assert.That(result[1].SizeVerdict, Is.EqualTo(ReleaseSizeVerdict.SuspiciouslySmall));
            Assert.That(result[1].Kbps, Is.EqualTo(250));
        }

        [Test]
        public void Rank_WhenMp3IsFarTooBig_ShouldMarkItSuspiciouslyLarge()
        {
            // Arrange
            var releases = new[] { Release("huge", "MP3-320", 900) };

            // Act
            var result = _helper.Rank(releases, _album, soulseekAvailable: true);

            // Assert
            Assert.That(result[0].SizeVerdict, Is.EqualTo(ReleaseSizeVerdict.SuspiciouslyLarge));
        }

        [Test]
        public void Rank_WhenAlbumLengthUnknown_ShouldJudgeSizeFromTheTrackCount()
        {
            // Arrange
            var releases = new[] { Release("mp3", "MP3-320", 320, seconds: 10 * 240) };

            // Act
            var result = _helper.Rank(releases, new ReleaseExpectation { TrackCount = 10 }, soulseekAvailable: true);

            // Assert
            Assert.That(result[0].Kbps, Is.EqualTo(320));
            Assert.That(result[0].SizeVerdict, Is.EqualTo(ReleaseSizeVerdict.Expected));
        }

        [Test]
        public void Rank_WhenNothingIsKnownAboutTheAlbum_ShouldLeaveTheSizeUnjudged()
        {
            // Arrange
            var releases = new[] { Release("flac", "FLAC", 900) };

            // Act
            var result = _helper.Rank(releases, new ReleaseExpectation(), soulseekAvailable: true);

            // Assert
            Assert.That(result[0].Kbps, Is.Null);
            Assert.That(result[0].SizeVerdict, Is.EqualTo(ReleaseSizeVerdict.Unknown));
        }

        [Test]
        public void Rank_WhenOtherwiseEqual_ShouldPutSoulseekFirst()
        {
            // Arrange
            var releases = new[] { Release("torrent", "FLAC", 900), Soulseek("soulseek", "FLAC", 900) };

            // Act
            var result = _helper.Rank(releases, _album, soulseekAvailable: true);

            // Assert
            Assert.That(result.Select(x => x.Release.Guid), Is.EqualTo(new[] { "soulseek", "torrent" }));
            Assert.That(result[0].Protocol, Is.EqualTo(ReleaseProtocol.Soulseek));
            Assert.That(result[0].IsRecommended, Is.True);
        }

        [Test]
        public void Rank_WhenSoulseekHasAWorseFormat_ShouldStillPreferTheBetterFormat()
        {
            // Arrange
            var releases = new[] { Soulseek("soulseek-mp3", "MP3-320", 320), Release("torrent-flac", "FLAC", 900) };

            // Act
            var result = _helper.Rank(releases, _album, soulseekAvailable: true);

            // Assert
            Assert.That(result[0].Release.Guid, Is.EqualTo("torrent-flac"));
        }

        [Test]
        public void Rank_WhenSoulseekIsDisconnected_ShouldMarkSoulseekUnavailableAndRecommendSomethingElse()
        {
            // Arrange
            var releases = new[] { Soulseek("soulseek", "FLAC", 900), Release("torrent", "MP3-320", 320) };

            // Act
            var result = _helper.Rank(releases, _album, soulseekAvailable: false);

            // Assert
            Assert.That(result.Select(x => x.Release.Guid), Is.EqualTo(new[] { "torrent", "soulseek" }));
            Assert.That(result[1].IsUnavailable, Is.True);
            Assert.That(result[1].IsRecommended, Is.False);
            Assert.That(result[0].IsRecommended, Is.True);
        }

        [Test]
        public void Rank_WhenLidarrRejectedARelease_ShouldNeverRecommendIt()
        {
            // Arrange
            var releases = new[] { Release("rejected", "FLAC 24bit", 2800, rejections: ["Size is bigger than the quality profile allows"]), Release("fine", "MP3-VBR-V0", 245) };

            // Act
            var result = _helper.Rank(releases, _album, soulseekAvailable: true);

            // Assert
            Assert.That(result[0].Release.Guid, Is.EqualTo("fine"));
            Assert.That(result.Single(x => x.IsRecommended).Release.Guid, Is.EqualTo("fine"));
        }

        [Test]
        public void Rank_WhenEveryReleaseIsRejected_ShouldRecommendNone()
        {
            // Arrange
            var releases = new[] { Release("a", "FLAC", 900, rejections: ["Blocklisted"]), Release("b", "MP3-320", 320, rejections: ["Not wanted"]) };

            // Act
            var result = _helper.Rank(releases, _album, soulseekAvailable: true);

            // Assert
            Assert.That(result.Any(x => x.IsRecommended), Is.False);
        }

        [Test]
        public void Rank_WhenATorrentHasNoSeeders_ShouldRankItBelowASeededOne()
        {
            // Arrange
            var releases = new[] { Release("dead", "FLAC", 900, seeders: 0), Release("alive", "FLAC", 900, seeders: 3) };

            // Act
            var result = _helper.Rank(releases, _album, soulseekAvailable: true);

            // Assert
            Assert.That(result.Select(x => x.Release.Guid), Is.EqualTo(new[] { "alive", "dead" }));
        }

        [Test]
        public void Rank_ShouldPreferHiResOverLosslessOverLossy()
        {
            // Arrange
            var releases = new[] { Release("mp3", "MP3-320", 320), Release("flac", "FLAC", 900), Release("hires", "FLAC 24bit", 2800) };

            // Act
            var result = _helper.Rank(releases, _album, soulseekAvailable: true);

            // Assert
            Assert.That(result.Select(x => x.Release.Guid), Is.EqualTo(new[] { "hires", "flac", "mp3" }));
        }

        [Test]
        public void Rank_WithNoReleases_ShouldReturnNothing()
        {
            // Act
            var result = _helper.Rank([], _album, soulseekAvailable: true);

            // Assert
            Assert.That(result, Is.Empty);
        }

        [TestCase("SoulseekDownloadProtocol", "Slskd", ReleaseProtocol.Soulseek)]
        [TestCase("TorrentDownloadProtocol", "My slskd", ReleaseProtocol.Soulseek)]
        [TestCase("TorrentDownloadProtocol", "Lantern", ReleaseProtocol.Torrent)]
        [TestCase("torrent", "Lantern", ReleaseProtocol.Torrent)]
        [TestCase("UsenetDownloadProtocol", "Driftnet", ReleaseProtocol.Usenet)]
        [TestCase("YoutubeDownloadProtocol", "YouTube", ReleaseProtocol.Other)]
        [TestCase(null, null, ReleaseProtocol.Other)]
        public void GetProtocol_ShouldReadTheProtocolAndIndexer(string? protocol, string? indexer, ReleaseProtocol expected)
        {
            // Act
            var result = ReleaseScoringHelper.GetProtocol(new LidarrRelease { Protocol = protocol, Indexer = indexer });

            // Assert
            Assert.That(result, Is.EqualTo(expected));
        }

        [TestCase("Artist - Album (2024) [FLAC] [12 tracks]", 12)]
        [TestCase("Artist - Album [1 track]", 1)]
        [TestCase("Artist - Album [MP3] 9 trk", 9)]
        [TestCase("Artist - Album (11 files)", 11)]
        [TestCase("Artist - Album [FLAC 1000kbps]", null)]
        [TestCase("Artist - 1999 Tracks Of Gold", null)]
        public void GetTrackCount_ShouldReadACountFromTheTitle(string title, int? expected)
        {
            // Act
            var result = ReleaseScoringHelper.GetTrackCount(title);

            // Assert
            Assert.That(result, Is.EqualTo(expected));
        }
    }
}
