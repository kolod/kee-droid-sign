using System;
using System.Linq;
using KeeDroidSign.Settings;
using KeePassLib;
using Xunit;

namespace KeeDroidSign.Tests.Settings
{
    public class SettingsResolverTests
    {
        private static readonly string[] DatabaseKeys =
        {
            "Default.CommonName", "Default.Country", "Default.GitHubOwner", "Default.Locality",
            "Default.Organization", "Default.OrganizationalUnit", "Default.State", "DeveloperConsoleUrl",
            "GitHubEnvironment", "KeySize", "PasswordLength", "RootGroup", "Secret.KeyAlias",
            "Secret.KeyPassword", "Secret.KeystoreBase64", "Secret.StorePassword", "SettingsVersion",
            "TokenEntryUuid", "ValidityYears",
        };

        private static PluginSettings Custom()
        {
            var s = new PluginSettings();
            s.RootGroup = "Android Keys";
            s.TokenEntryUuid = "0123456789ABCDEF0123456789ABCDEF";
            s.KeySize = 3072;
            s.ValidityYears = 40;
            s.PasswordLength = 48;
            s.SecretKeyAlias = "RELEASE_ALIAS";
            s.DefaultCommonName = "Acme";
            s.DefaultCountry = "UA";
            s.DefaultGitHubOwner = "acme";
            s.DefaultEnvironment = "release";
            s.DeveloperConsoleUrl = "https://play.google.com/console/u/0/developers/1";
            return s;
        }

        [Fact]
        public void Load_StoredSettings_WinOverLocalForEveryMovedValue()
        {
            var db = new PwDatabase();
            SettingsResolver.SaveDatabase(Custom(), new DatabaseSettingsStore(db));
            var local = new PluginSettingsTests.DictionaryStore();
            local.Set("RootGroup", "Local Group");
            local.Set("KeySize", "2048");
            local.Set("Default.GitHubOwner", "someone-else");
            local.Set("GitHubEnvironment", "");

            PluginSettings s = SettingsResolver.Load(new DatabaseSettingsStore(db), local);

            Assert.Equal("Android Keys", s.RootGroup);
            Assert.Equal(3072, s.KeySize);
            Assert.Equal("acme", s.DefaultGitHubOwner);
            Assert.Equal("release", s.DefaultEnvironment);
            Assert.Equal("RELEASE_ALIAS", s.SecretKeyAlias);
            Assert.Equal("https://play.google.com/console/u/0/developers/1", s.DeveloperConsoleUrl);
        }

        [Fact]
        public void Load_MarkedDatabaseWithMissingKey_TakesBuiltInDefaultNotLocalValue()
        {
            var db = new PwDatabase();
            var store = new DatabaseSettingsStore(db);
            store.Set(SettingsResolver.MarkerKey, "1");
            store.Set("RootGroup", "Android Keys");
            var local = new PluginSettingsTests.DictionaryStore();
            local.Set("KeySize", "2048");
            local.Set("GitHubEnvironment", "staging");

            PluginSettings s = SettingsResolver.Load(store, local);

            Assert.Equal("Android Keys", s.RootGroup);
            Assert.Equal(4096, s.KeySize);
            Assert.Equal(string.Empty, s.DefaultEnvironment);
        }

        [Fact]
        public void Load_NoMarker_SeedsFromLocalConfiguration()
        {
            var db = new PwDatabase();
            var local = new PluginSettingsTests.DictionaryStore();
            Custom().SaveDatabaseLevel(local);

            PluginSettings s = SettingsResolver.Load(new DatabaseSettingsStore(db), local);

            Assert.Equal("Android Keys", s.RootGroup);
            Assert.Equal(3072, s.KeySize);
            Assert.Equal("acme", s.DefaultGitHubOwner);
        }

        [Fact]
        public void Load_NoMarkerAndNoLocalConfiguration_IsDefaultsWithReleaseEnvironment()
        {
            PluginSettings s = SettingsResolver.Load(
                new DatabaseSettingsStore(new PwDatabase()), new PluginSettingsTests.DictionaryStore());

            Assert.Equal("DroidSign", s.RootGroup);
            Assert.Equal(PluginSettings.NewInstallEnvironment, s.DefaultEnvironment);
        }

        [Fact]
        public void Load_NoMarkerAndLegacyConfigurationWithEmptyEnvironment_KeepsRepositoryLevel()
        {
            var local = new PluginSettingsTests.DictionaryStore();
            new PluginSettings().SaveDatabaseLevel(local);

            PluginSettings s = SettingsResolver.Load(new DatabaseSettingsStore(new PwDatabase()), local);

            Assert.Equal(string.Empty, s.DefaultEnvironment);
        }

        [Fact]
        public void Load_SaveAfterKeyChange_AlwaysComesFromLocal()
        {
            var db = new PwDatabase();
            SettingsResolver.SaveDatabase(Custom(), new DatabaseSettingsStore(db));
            var local = new PluginSettingsTests.DictionaryStore();
            SettingsResolver.WriteSaveAfterKeyChange(local, false);

            Assert.False(SettingsResolver.Load(new DatabaseSettingsStore(db), local).SaveAfterKeyChange);
        }

        [Fact]
        public void SaveDatabase_ThenLoad_RoundTripsAndWritesMarker()
        {
            var db = new PwDatabase();
            var store = new DatabaseSettingsStore(db);

            SettingsResolver.SaveDatabase(Custom(), store);
            PluginSettings loaded = SettingsResolver.Load(store, new PluginSettingsTests.DictionaryStore());

            Assert.True(SettingsResolver.HasStoredSettings(store));
            Assert.Equal("Android Keys", loaded.RootGroup);
            Assert.Equal("0123456789ABCDEF0123456789ABCDEF", loaded.TokenEntryUuid);
            Assert.Equal(48, loaded.PasswordLength);
            Assert.Equal("Acme", loaded.DefaultCommonName);
            Assert.Equal("UA", loaded.DefaultCountry);
        }

        [Fact]
        public void SaveDatabase_SecondTimeWithSameValues_DoesNotMarkModified()
        {
            var db = new PwDatabase();
            var store = new DatabaseSettingsStore(db);
            SettingsResolver.SaveDatabase(Custom(), store);
            db.Modified = false;

            SettingsResolver.SaveDatabase(Custom(), store);

            Assert.False(db.Modified);
        }

        [Fact]
        public void SaveDatabase_WritesExactlyTheDatabaseLevelKeys_NeverThePreference()
        {
            var db = new PwDatabase();

            SettingsResolver.SaveDatabase(Custom(), new DatabaseSettingsStore(db));

            string[] written = db.CustomData.Select(p => p.Key).OrderBy(k => k, StringComparer.Ordinal).ToArray();
            Assert.Equal(DatabaseKeys.Select(k => "DroidSign." + k).ToArray(), written);
            Assert.DoesNotContain(written, k => k.EndsWith("SaveAfterKeyChange"));
        }

        [Fact]
        public void Preference_DefaultsToTrueAndRoundTrips()
        {
            var local = new PluginSettingsTests.DictionaryStore();
            Assert.True(SettingsResolver.ReadSaveAfterKeyChange(local));

            SettingsResolver.WriteSaveAfterKeyChange(local, false);
            Assert.False(SettingsResolver.ReadSaveAfterKeyChange(local));

            SettingsResolver.WriteSaveAfterKeyChange(local, true);
            Assert.True(SettingsResolver.ReadSaveAfterKeyChange(local));
        }

        [Fact]
        public void Preference_IsNotStoredInAnyDatabase()
        {
            var a = new PwDatabase();
            var b = new PwDatabase();
            var local = new PluginSettingsTests.DictionaryStore();
            SettingsResolver.WriteSaveAfterKeyChange(local, false);
            SettingsResolver.SaveDatabase(Custom(), new DatabaseSettingsStore(a));
            SettingsResolver.SaveDatabase(Custom(), new DatabaseSettingsStore(b));

            Assert.False(SettingsResolver.Load(new DatabaseSettingsStore(a), local).SaveAfterKeyChange);
            Assert.False(SettingsResolver.Load(new DatabaseSettingsStore(b), local).SaveAfterKeyChange);
            Assert.Null(new DatabaseSettingsStore(a).Get("SaveAfterKeyChange"));
        }
    }
}
