using KeeDroidSign.Settings;
using KeeDroidSign.Tests.Support;
using KeePassLib;
using Xunit;

namespace KeeDroidSign.Tests.Settings
{
    /// <summary>A database can be edited by hand, by another plugin version, or merged: operations must never see invalid values.</summary>
    public class InvalidStoredSettingsTests
    {
        private static PwDatabase DatabaseWith(params string[] keyValues)
        {
            PwDatabase db = TestDatabase.Create();
            db.CustomData.Set("DroidSign." + SettingsResolver.MarkerKey, "1");
            for (int i = 0; i < keyValues.Length; i += 2)
                db.CustomData.Set("DroidSign." + keyValues[i], keyValues[i + 1]);
            return db;
        }

        private static PluginSettings Load(PwDatabase db) =>
            SettingsResolver.Load(new DatabaseSettingsStore(db), new PluginSettingsTests.DictionaryStore());

        private static PluginSettings LoadUnchecked(PwDatabase db) =>
            SettingsResolver.LoadUnchecked(new DatabaseSettingsStore(db), new PluginSettingsTests.DictionaryStore());

        [Fact]
        public void Load_ReplacesEachInvalidValueWithItsDefault_AndKeepsTheValidOnes()
        {
            PwDatabase db = DatabaseWith(
                "KeySize", "0", "ValidityYears", "5", "PasswordLength", "999", "RootGroup", "a/b",
                "TokenEntryUuid", "xyz", "DeveloperConsoleUrl", "http://x", "GitHubEnvironment", "bad/name",
                "Default.GitHubOwner", "bad owner", "Default.Organization", "Acme");

            PluginSettings s = Load(db);

            Assert.Equal(4096, s.KeySize);
            Assert.Equal(30, s.ValidityYears);
            Assert.Equal(32, s.PasswordLength);
            Assert.Equal("DroidSign", s.RootGroup);
            Assert.Equal(string.Empty, s.TokenEntryUuid);
            Assert.Equal(string.Empty, s.DeveloperConsoleUrl);
            Assert.Equal(string.Empty, s.DefaultEnvironment);
            Assert.Equal(string.Empty, s.DefaultGitHubOwner);
            Assert.Equal("Acme", s.DefaultOrganization);
            s.Validate();
        }

        [Fact]
        public void Load_InvalidSecretNames_ResetTogether()
        {
            PwDatabase db = DatabaseWith("Secret.KeyAlias", "GITHUB_X", "Secret.StorePassword", "MY_STORE_PW");

            PluginSettings s = Load(db);

            Assert.Equal("ANDROID_KEY_ALIAS", s.SecretKeyAlias);
            Assert.Equal("ANDROID_KEYSTORE_PASSWORD", s.SecretStorePassword);
            s.Validate();
        }

        [Fact]
        public void Load_InvalidCertificateOwner_ClearsTheOwnerFields()
        {
            PwDatabase db = DatabaseWith("Default.Country", "UKR", "Default.CommonName", "Acme");

            PluginSettings s = Load(db);

            Assert.Equal(string.Empty, s.DefaultCountry);
            Assert.Equal(string.Empty, s.DefaultCommonName);
            s.Validate();
        }

        [Fact]
        public void Load_ValidStoredSettings_AreReturnedUnchanged()
        {
            PwDatabase db = DatabaseWith("KeySize", "3072", "ValidityYears", "40", "RootGroup", "Android Keys");

            PluginSettings s = Load(db);

            Assert.Equal(3072, s.KeySize);
            Assert.Equal(40, s.ValidityYears);
            Assert.Equal("Android Keys", s.RootGroup);
        }

        [Fact]
        public void LoadUnchecked_KeepsInvalidValuesSoTheEditorCanShowThem()
        {
            PwDatabase db = DatabaseWith("ValidityYears", "5");

            PluginSettings s = LoadUnchecked(db);

            Assert.Equal(5, s.ValidityYears);
            Assert.Throws<System.ArgumentException>(() => s.Validate());
        }

        [Fact]
        public void Load_InvalidSeedFromLocalConfiguration_IsAlsoReplaced()
        {
            var local = new PluginSettingsTests.DictionaryStore();
            local.Set("RootGroup", "x");
            local.Set("KeySize", "1");

            PluginSettings s = SettingsResolver.Load(new DatabaseSettingsStore(TestDatabase.Create()), local);

            Assert.Equal(4096, s.KeySize);
        }
    }
}
