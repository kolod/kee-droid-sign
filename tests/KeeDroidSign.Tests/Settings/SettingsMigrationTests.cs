using System.Linq;
using KeeDroidSign.Settings;
using KeeDroidSign.Tests.Support;
using KeePassLib;
using Xunit;

namespace KeeDroidSign.Tests.Settings
{
    /// <summary>User Story 3: upgrading keeps the settings and never modifies a database by using it.</summary>
    public class SettingsMigrationTests
    {
        private static PluginSettingsTests.DictionaryStore LegacyLocal()
        {
            var local = new PluginSettingsTests.DictionaryStore();
            var s = new PluginSettings();
            s.RootGroup = "Android Keys";
            s.TokenEntryUuid = "0123456789ABCDEF0123456789ABCDEF";
            s.DefaultGitHubOwner = "acme";
            s.DefaultEnvironment = string.Empty;
            s.SaveDatabaseLevel(local);
            SettingsResolver.WriteSaveAfterKeyChange(local, false);
            return local;
        }

        [Fact]
        public void Load_Seeded_DoesNotModifyTheDatabaseOrTheLocalConfiguration()
        {
            PwDatabase db = TestDatabase.Create();
            var local = LegacyLocal();
            int localCount = local.Values.Count;
            int customDataCount = db.CustomData.Count;

            PluginSettings s = SettingsResolver.Load(new DatabaseSettingsStore(db), local);

            Assert.Equal("Android Keys", s.RootGroup);
            Assert.Equal("acme", s.DefaultGitHubOwner);
            Assert.False(db.Modified);
            Assert.Equal(customDataCount, db.CustomData.Count);
            Assert.Equal(localCount, local.Values.Count);
        }

        [Fact]
        public void SaveDatabase_OfSeededSettings_StoresEveryValueAndTheMarker()
        {
            PwDatabase db = TestDatabase.Create();
            var store = new DatabaseSettingsStore(db);
            PluginSettings seeded = SettingsResolver.Load(store, LegacyLocal());

            SettingsResolver.SaveDatabase(seeded, store);

            Assert.True(db.Modified);
            Assert.True(SettingsResolver.HasStoredSettings(store));
            PluginSettings reopened = SettingsResolver.Load(store, new PluginSettingsTests.DictionaryStore());
            Assert.Equal("Android Keys", reopened.RootGroup);
            Assert.Equal("0123456789ABCDEF0123456789ABCDEF", reopened.TokenEntryUuid);
            Assert.Equal("acme", reopened.DefaultGitHubOwner);
        }

        [Fact]
        public void Load_StoredSettings_IgnoreADifferentLocalConfiguration()
        {
            PwDatabase db = TestDatabase.Create();
            var store = new DatabaseSettingsStore(db);
            SettingsResolver.SaveDatabase(new PluginSettings { RootGroup = "Stored" }, store);

            PluginSettings s = SettingsResolver.Load(store, LegacyLocal());

            Assert.Equal("Stored", s.RootGroup);
            Assert.Equal(string.Empty, s.DefaultGitHubOwner);
            Assert.Equal(string.Empty, s.TokenEntryUuid);
        }

        [Fact]
        public void Load_DatabaseWithOnlyTheConsoleAddressFromRelease112_KeepsItAndSeedsTheRest()
        {
            PwDatabase db = TestDatabase.Create();
            db.CustomData.Set("DroidSign.DeveloperConsoleUrl", "https://play.google.com/console/u/0/developers/9");
            var store = new DatabaseSettingsStore(db);

            PluginSettings s = SettingsResolver.Load(store, LegacyLocal());

            Assert.False(SettingsResolver.HasStoredSettings(store));
            Assert.Equal("https://play.google.com/console/u/0/developers/9", s.DeveloperConsoleUrl);
            Assert.Equal("Android Keys", s.RootGroup);
        }

        [Fact]
        public void Load_NewInstallation_UsesBuiltInDefaultsWithReleaseEnvironment()
        {
            PluginSettings s = SettingsResolver.Load(
                new DatabaseSettingsStore(TestDatabase.Create()), new PluginSettingsTests.DictionaryStore());

            Assert.Equal("DroidSign", s.RootGroup);
            Assert.Equal("release", s.DefaultEnvironment);
        }
    }
}
