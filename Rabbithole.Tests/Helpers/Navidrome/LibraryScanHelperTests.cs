using Moq;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Helpers.Navidrome;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Helpers.Navidrome
{
    [TestFixture]
    public class LibraryScanHelperTests
    {
        private const int UserId = 1;
        private static readonly DateTimeOffset _now = new(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);

        private List<string> _calls = null!;
        private Queue<NavidromeScanStatus> _statuses = null!;
        private Mock<INavidromeClient> _navidromeClient = null!;
        private InstantTimeProvider _timeProvider = null!;
        private LibraryScanHelper _helper = null!;

        [SetUp]
        public void SetUp()
        {
            _calls = [];
            _statuses = [];
            _timeProvider = new InstantTimeProvider(_now);
            _navidromeClient = MockFactory.CreateNavidromeClient();
            _navidromeClient
                .Setup(x => x.GetScanStatus(It.IsAny<NavidromeCredentials>()))
                .Callback(() => _calls.Add("status"))
                .ReturnsAsync(() => _statuses.Count > 1 ? _statuses.Dequeue() : _statuses.Peek());
            _helper = new LibraryScanHelper(_navidromeClient.Object, MockFactory.CreateUserCredentialsHelper(UserId).Object, _timeProvider);
        }

        private void SetUpStatuses(params (bool Scanning, string LastScan)[] statuses)
        {
            foreach (var (scanning, lastScan) in statuses)
            {
                _statuses.Enqueue(new NavidromeScanStatus { Scanning = scanning, LastScan = lastScan });
            }
        }

        private void SetUpStartScan(bool allowed) =>
            _navidromeClient.Setup(x => x.StartScan(It.IsAny<NavidromeCredentials>())).Callback(() => _calls.Add("start")).ReturnsAsync(allowed);

        [Test]
        public async Task ScanForNewFiles_ForAnAdmin_ShouldStartAScanAndWaitForItToFinish()
        {
            // Arrange
            SetUpStartScan(true);
            SetUpStatuses((false, "10:00"), (true, "10:00"), (true, "10:00"), (false, "12:00"));

            // Act
            var scanned = await _helper.ScanForNewFiles(UserId);

            // Assert
            Assert.That(scanned, Is.True);
            Assert.That(_calls, Is.EqualTo(new[] { "status", "start", "status", "status", "status" }));
        }

        [Test]
        public async Task ScanForNewFiles_WhenAScanIsAlreadyRunning_ShouldStartAnotherOnceItHasFinished()
        {
            // Arrange
            SetUpStartScan(true);
            SetUpStatuses((true, "10:00"), (true, "10:00"), (false, "12:00"), (false, "12:01"));

            // Act
            var scanned = await _helper.ScanForNewFiles(UserId);

            // Assert
            Assert.That(scanned, Is.True);
            Assert.That(_calls, Is.EqualTo(new[] { "status", "status", "status", "start", "status" }));
        }

        [Test]
        public async Task ScanForNewFiles_WhenTheScanNeverFinishes_ShouldGiveUp()
        {
            // Arrange
            SetUpStartScan(true);
            SetUpStatuses((false, "10:00"), (true, "10:00"));

            // Act
            var scanned = await _helper.ScanForNewFiles(UserId);

            // Assert
            Assert.That(scanned, Is.False);
            Assert.That(_timeProvider.Now - _now, Is.EqualTo(LibraryScanHelper.ScanTimeout));
        }

        [Test]
        public async Task ScanForNewFiles_WhenAnotherScanNeverFinishes_ShouldGiveUpWithoutStartingOne()
        {
            // Arrange
            SetUpStartScan(true);
            SetUpStatuses((true, "10:00"));

            // Act
            var scanned = await _helper.ScanForNewFiles(UserId);

            // Assert
            Assert.That(scanned, Is.False);
            Assert.That(_calls, Does.Not.Contain("start"));
        }

        [Test]
        public async Task ScanForNewFiles_WhenTheUserIsNotAnAdmin_ShouldWaitForNavidromesOwnScan()
        {
            // Arrange
            SetUpStartScan(false);
            SetUpStatuses((false, "10:00"), (false, "10:00"), (true, "10:00"), (false, "12:00"));

            // Act
            var scanned = await _helper.ScanForNewFiles(UserId);

            // Assert
            Assert.That(scanned, Is.True);
            Assert.That(_statuses, Has.Count.EqualTo(1));
        }

        [Test]
        public async Task ScanForNewFiles_WhenTheUserIsNotAnAdminAndNavidromeDoesNotScan_ShouldGiveUp()
        {
            // Arrange
            SetUpStartScan(false);
            SetUpStatuses((false, "10:00"));

            // Act
            var scanned = await _helper.ScanForNewFiles(UserId);

            // Assert
            Assert.That(scanned, Is.False);
            Assert.That(_timeProvider.Now - _now, Is.EqualTo(LibraryScanHelper.WatcherTimeout));
        }

        [Test]
        public async Task ScanForNewFiles_WhenTheUserIsGone_ShouldDoNothing()
        {
            // Act
            var scanned = await _helper.ScanForNewFiles(99);

            // Assert
            Assert.That(scanned, Is.False);
            Assert.That(_calls, Is.Empty);
        }
    }
}
