using Hangfire.Common;
using Microsoft.EntityFrameworkCore;
using Moq;
using Rabbithole.Domain.DTOs.Settings.Requests;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Interfaces.Helpers.ListenBrainz;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Settings;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Settings
{
    [TestFixture]
    public class AccountSettingsServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private Mock<IListenBrainzClient> _listenBrainzClient = null!;
        private List<Job> _jobs = null!;
        private AccountSettingsService _accountSettingsService = null!;
        private int _userId;

        protected override async Task CustomSetUp()
        {
            var user = await TestDatabaseSeedHelper.SeedTestUser(DbContext);
            _userId = user.Id;
            _listenBrainzClient = MockFactory.CreateListenBrainzClient();
            _jobs = [];
            _accountSettingsService = new AccountSettingsService(DbContext, _listenBrainzClient.Object, MockFactory.CreateCurrentUserHelper(_userId).Object, MockFactory.CreateBackgroundJobClient(_jobs).Object);
        }

        private Task<string?> GetStoredUsername()
        {
            return DbContext.Users.AsNoTracking().Where(x => x.Id == _userId).Select(x => x.ListenBrainzUsername).SingleAsync();
        }

        [Test]
        public async Task GetAccountSettings_WhenNotLinked_ShouldReturnNoListenBrainzUsername()
        {
            // Act
            var result = await _accountSettingsService.GetAccountSettings();

            // Assert
            Assert.That(result.ListenBrainzUsername, Is.Null);
        }

        [Test]
        public async Task GetAccountSettings_WhenLinked_ShouldReturnListenBrainzUsername()
        {
            // Arrange
            var linked = await TestDatabaseSeedHelper.SeedTestUser(DbContext, "second", listenBrainzUsername: "rob");
            var service = new AccountSettingsService(DbContext, _listenBrainzClient.Object, MockFactory.CreateCurrentUserHelper(linked.Id).Object, MockFactory.CreateBackgroundJobClient(_jobs).Object);

            // Act
            var result = await service.GetAccountSettings();

            // Assert
            Assert.That(result.ListenBrainzUsername, Is.EqualTo("rob"));
        }

        [Test]
        public async Task UpdateListenBrainzUsername_WhenListenBrainzKnowsTheUser_ShouldSaveTrimmedUsername()
        {
            // Arrange
            _listenBrainzClient.Setup(x => x.UserExists("rob")).ReturnsAsync(true);

            // Act
            var result = await _accountSettingsService.UpdateListenBrainzUsername(new UpdateListenBrainzUsernameRequest { Username = "  rob " });

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(await GetStoredUsername(), Is.EqualTo("rob"));
        }

        [Test]
        public async Task UpdateListenBrainzUsername_WhenLinked_ShouldQueueAFreshImportOfTheListens()
        {
            // Arrange
            var user = await DbContext.Users.SingleAsync(x => x.Id == _userId);
            user.ListenBrainzImportedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            await DbContext.SaveChangesAsync();
            _listenBrainzClient.Setup(x => x.UserExists("rob")).ReturnsAsync(true);

            // Act
            await _accountSettingsService.UpdateListenBrainzUsername(new UpdateListenBrainzUsernameRequest { Username = "rob" });

            // Assert
            var importedAt = await DbContext.Users.AsNoTracking().Where(x => x.Id == _userId).Select(x => x.ListenBrainzImportedAt).SingleAsync();
            Assert.That(importedAt, Is.Null);
            Assert.That(_jobs, Has.Count.EqualTo(1));
            Assert.That(_jobs[0].Method.Name, Is.EqualTo("ImportListens"));
            Assert.That(_jobs[0].Args[0], Is.EqualTo(_userId));
        }

        [Test]
        public async Task UpdateListenBrainzUsername_WhenUnlinked_ShouldQueueNoImport()
        {
            // Act
            await _accountSettingsService.UpdateListenBrainzUsername(new UpdateListenBrainzUsernameRequest { Username = "" });

            // Assert
            Assert.That(_jobs, Is.Empty);
        }

        [Test]
        public async Task UpdateListenBrainzUsername_WhenListenBrainzHasNoSuchUser_ShouldReturnNotFoundAndSaveNothing()
        {
            // Arrange
            _listenBrainzClient.Setup(x => x.UserExists("nobody")).ReturnsAsync(false);

            // Act
            var result = await _accountSettingsService.UpdateListenBrainzUsername(new UpdateListenBrainzUsernameRequest { Username = "nobody" });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("ListenBrainz has no user called nobody"));
            Assert.That(await GetStoredUsername(), Is.Null);
        }

        [Test]
        public async Task UpdateListenBrainzUsername_WithBlankUsername_ShouldUnlinkWithoutAskingListenBrainz()
        {
            // Arrange
            var linked = await TestDatabaseSeedHelper.SeedTestUser(DbContext, "second", listenBrainzUsername: "rob");
            var service = new AccountSettingsService(DbContext, _listenBrainzClient.Object, MockFactory.CreateCurrentUserHelper(linked.Id).Object, MockFactory.CreateBackgroundJobClient(_jobs).Object);

            // Act
            var result = await service.UpdateListenBrainzUsername(new UpdateListenBrainzUsernameRequest { Username = "   " });

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(await DbContext.Users.AsNoTracking().Where(x => x.Id == linked.Id).Select(x => x.ListenBrainzUsername).SingleAsync(), Is.Null);
            _listenBrainzClient.Verify(x => x.UserExists(It.IsAny<string>()), Times.Never);
        }

        [Test]
        public async Task UpdateListenBrainzUsername_WhenSignedInUserNoLongerExists_ShouldReturnNotFound()
        {
            // Arrange
            var service = new AccountSettingsService(DbContext, _listenBrainzClient.Object, MockFactory.CreateCurrentUserHelper(9999).Object, MockFactory.CreateBackgroundJobClient(_jobs).Object);

            // Act
            var result = await service.UpdateListenBrainzUsername(new UpdateListenBrainzUsernameRequest { Username = null });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("User not found"));
        }

        [Test]
        public async Task UpdateListenBrainzUsername_WhenListenBrainzUnreachable_ShouldThrowExternalServiceException()
        {
            // Arrange
            _listenBrainzClient.Setup(x => x.UserExists("rob")).ThrowsAsync(new ExternalServiceException("Could not reach ListenBrainz"));

            // Act & Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => _accountSettingsService.UpdateListenBrainzUsername(new UpdateListenBrainzUsernameRequest { Username = "rob" }));
        }

        [Test]
        public async Task GetAccountSettings_ShouldReturnWhetherRadioSkipsLiveSongs()
        {
            // Arrange
            await DbContext.Users.Where(x => x.Id == _userId).ExecuteUpdateAsync(setters => setters.SetProperty(x => x.RadioSkipsLiveSongs, true));

            // Act
            var result = await _accountSettingsService.GetAccountSettings();

            // Assert
            Assert.That(result.RadioSkipsLiveSongs, Is.True);
        }

        [TestCase(true)]
        [TestCase(false)]
        public async Task UpdateRadioSettings_ShouldStoreTheChoice(bool skipLiveSongs)
        {
            // Arrange
            await DbContext.Users.Where(x => x.Id == _userId).ExecuteUpdateAsync(setters => setters.SetProperty(x => x.RadioSkipsLiveSongs, !skipLiveSongs));

            // Act
            var result = await _accountSettingsService.UpdateRadioSettings(new UpdateRadioSettingsRequest { SkipLiveSongs = skipLiveSongs });

            // Assert
            Assert.That(result.Success, Is.True);
            var stored = await DbContext.Users.AsNoTracking().Where(x => x.Id == _userId).Select(x => x.RadioSkipsLiveSongs).SingleAsync();
            Assert.That(stored, Is.EqualTo(skipLiveSongs));
        }

        [Test]
        public async Task UpdateRadioSettings_WhenUserMissing_ShouldReturnNotFound()
        {
            // Arrange
            var service = new AccountSettingsService(DbContext, _listenBrainzClient.Object, MockFactory.CreateCurrentUserHelper(999).Object, MockFactory.CreateBackgroundJobClient(_jobs).Object);

            // Act
            var result = await service.UpdateRadioSettings(new UpdateRadioSettingsRequest { SkipLiveSongs = true });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("User not found"));
        }
    }
}
