using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Helpers.Settings;
using Rabbithole.Tests.Infrastructure;

namespace Rabbithole.Tests.Helpers.Settings
{
    [TestFixture]
    public class EnvironmentalSettingHelperTests : DatabaseIntegrationTestBase
    {
        private ServiceProvider _serviceProvider = null!;
        private EnvironmentalSettingHelper _environmentalSettingHelper = null!;

        protected override async Task CustomSetUp()
        {
            await TestDatabaseSeedHelper.SeedEnvironmentalSetting(DbContext, EnvironmentalSettingEnum.HangfireUsername, "admin");

            // The helper is a singleton that opens its own scope, so it gets a provider pointing at the test database
            _serviceProvider = new ServiceCollection()
                .AddDbContext<AppDbContext>(options => options
                    .UseNpgsql(TestContainerSetup.ConnectionString)
                    .UseLazyLoadingProxies())
                .BuildServiceProvider();

            _environmentalSettingHelper = new EnvironmentalSettingHelper(_serviceProvider);
            await _environmentalSettingHelper.LoadEnvironmentalSettings();
        }

        [TearDown]
        public async Task DisposeServiceProvider()
        {
            await _serviceProvider.DisposeAsync();
        }

        [Test]
        public void GetEnvironmentalSettingValue_WithLoadedSetting_ShouldReturnValue()
        {
            // Act
            var value = _environmentalSettingHelper.GetEnvironmentalSettingValue(EnvironmentalSettingEnum.HangfireUsername);

            // Assert
            Assert.That(value, Is.EqualTo("admin"));
        }

        [Test]
        public void GetEnvironmentalSettingValue_WithMissingSetting_ShouldThrowKeyNotFound()
        {
            // Act & Assert
            Assert.Throws<KeyNotFoundException>(() => _environmentalSettingHelper.GetEnvironmentalSettingValue(EnvironmentalSettingEnum.ProjectMonitorApiKey));
        }

        [Test]
        public async Task UpdateEnvironmentalSettingValue_WithExistingSetting_ShouldPersistAndCache()
        {
            // Act
            var updated = await _environmentalSettingHelper.UpdateEnvironmentalSettingValue(EnvironmentalSettingEnum.HangfireUsername, "ben");

            // Assert
            Assert.That(updated, Is.True);
            Assert.That(_environmentalSettingHelper.GetEnvironmentalSettingValue(EnvironmentalSettingEnum.HangfireUsername), Is.EqualTo("ben"));
            var stored = await DbContext.EnvironmentalSettings.AsNoTracking().SingleAsync(x => x.Key == EnvironmentalSettingEnum.HangfireUsername.ToString());
            Assert.That(stored.Value, Is.EqualTo("ben"));
        }

        [Test]
        public async Task UpdateEnvironmentalSettingValue_WithMissingSetting_ShouldReturnFalse()
        {
            // Act
            var updated = await _environmentalSettingHelper.UpdateEnvironmentalSettingValue(EnvironmentalSettingEnum.ProjectMonitorApiKey, "key");

            // Assert
            Assert.That(updated, Is.False);
        }
    }
}
