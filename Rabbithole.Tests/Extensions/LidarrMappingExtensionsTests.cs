using Rabbithole.Domain.DTOs.Lidarr;
using Rabbithole.Domain.Extensions;
using System.Text.Json;

namespace Rabbithole.Tests.Extensions
{
    [TestFixture]
    public class LidarrMappingExtensionsTests
    {
        private static JsonElement[] Releases(string json) => JsonSerializer.Deserialize<JsonElement[]>(json)!;

        [Test]
        public void GetCoverUrl_ShouldPreferTheRemoteCover()
        {
            // Arrange
            var album = new LidarrAlbum
            {
                RemoteCover = "https://covers.test/remote.jpg",
                Images = [new LidarrImage { CoverType = "cover", RemoteUrl = "https://covers.test/image.jpg" }]
            };

            // Act / Assert
            Assert.That(album.GetCoverUrl(), Is.EqualTo("https://covers.test/remote.jpg"));
        }

        [Test]
        public void GetCoverUrl_WithoutARemoteCover_ShouldUseTheCoverImage()
        {
            // Arrange
            var album = new LidarrAlbum
            {
                Images = [new LidarrImage { CoverType = "disc", RemoteUrl = "https://covers.test/disc.jpg" }, new LidarrImage { CoverType = "Cover", RemoteUrl = "https://covers.test/cover.jpg" }]
            };

            // Act / Assert
            Assert.That(album.GetCoverUrl(), Is.EqualTo("https://covers.test/cover.jpg"));
        }

        [Test]
        public void GetCoverUrl_WithOnlyALocalLidarrPath_ShouldReturnNull()
        {
            // Arrange: Lidarr's own /MediaCover paths need its API key, so they're no use to the app
            var album = new LidarrAlbum { Images = [new LidarrImage { CoverType = "cover", Url = "/MediaCover/Albums/1/cover.jpg" }] };

            // Act / Assert
            Assert.That(album.GetCoverUrl(), Is.Null);
        }

        [Test]
        public void GetPictureUrl_ShouldFallBackFromPosterToFanart()
        {
            // Arrange
            var artist = new LidarrArtist { Images = [new LidarrImage { CoverType = "fanart", Url = "https://art.test/fanart.jpg" }] };

            // Act / Assert
            Assert.That(artist.GetPictureUrl(), Is.EqualTo("https://art.test/fanart.jpg"));
        }

        [Test]
        public void GetExpectedTrackCount_ShouldPreferTheStatistics()
        {
            // Arrange
            var album = new LidarrAlbum
            {
                Statistics = new LidarrAlbumStatistics { TrackCount = 11 },
                Releases = Releases("""[{"monitored":true,"trackCount":14}]""")
            };

            // Act / Assert
            Assert.That(album.GetExpectedTrackCount(), Is.EqualTo(11));
        }

        [Test]
        public void GetExpectedTrackCount_WithoutStatistics_ShouldUseTheMonitoredRelease()
        {
            // Arrange
            var album = new LidarrAlbum { Releases = Releases("""[{"monitored":false,"trackCount":20},{"monitored":true,"trackCount":12}]""") };

            // Act / Assert
            Assert.That(album.GetExpectedTrackCount(), Is.EqualTo(12));
        }

        [Test]
        public void GetExpectedTrackCount_WhenNothingIsKnown_ShouldReturnNull()
        {
            // Act / Assert
            Assert.That(new LidarrAlbum().GetExpectedTrackCount(), Is.Null);
        }

        [TestCase(10, 10, true)]
        [TestCase(10, 9, false)]
        [TestCase(0, 0, false)]
        public void IsComplete_ShouldNeedAFileForEveryTrack(int trackCount, int trackFileCount, bool expected)
        {
            // Arrange
            var album = new LidarrAlbum { Statistics = new LidarrAlbumStatistics { TrackCount = trackCount, TrackFileCount = trackFileCount } };

            // Act / Assert
            Assert.That(album.IsComplete(), Is.EqualTo(expected));
        }
    }
}
