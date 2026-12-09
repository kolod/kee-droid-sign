using System.Threading;
using System.Threading.Tasks;
using KeeDroidSign.Core.GitHub;
using KeeDroidSign.Services;
using KeeDroidSign.Settings;
using KeeDroidSign.Tests.Services;
using KeeDroidSign.Tests.Support;
using KeePassLib;
using KeePassLib.Security;
using Xunit;

namespace KeeDroidSign.Tests.Settings
{
    /// <summary>User Story 4: several open databases, each with its own settings.</summary>
    public class MultiDatabaseSettingsTests
    {
        private const string TokenA = "ghp_token_of_database_a";
        private const string TokenB = "ghp_token_of_database_b";

        private static PwDatabase Database(string rootGroup, string alias, string token)
        {
            PwDatabase db = TestDatabase.Create();
            var tokenEntry = new PwEntry(true, true);
            tokenEntry.Strings.Set(PwDefs.TitleField, new ProtectedString(false, "GitHub token"));
            tokenEntry.Strings.Set(PwDefs.PasswordField, new ProtectedString(true, token));
            db.RootGroup.AddEntry(tokenEntry, true);

            PluginSettings s = KeyServiceCreateTests.FastSettings();
            s.RootGroup = rootGroup;
            s.SecretKeyAlias = alias;
            s.TokenEntryUuid = tokenEntry.Uuid.ToHexString();
            SettingsResolver.SaveDatabase(s, new DatabaseSettingsStore(db));
            return db;
        }

        private static PluginSettings Load(PwDatabase db)
        {
            return SettingsResolver.Load(new DatabaseSettingsStore(db), new PluginSettingsTests.DictionaryStore());
        }

        [Fact]
        public void Load_ReturnsEachDatabasesOwnValues()
        {
            PwDatabase a = Database("Work Keys", "WORK_ALIAS", TokenA);
            PwDatabase b = Database("Personal Keys", "PERSONAL_ALIAS", TokenB);

            Assert.Equal("Work Keys", Load(a).RootGroup);
            Assert.Equal("WORK_ALIAS", Load(a).SecretKeyAlias);
            Assert.Equal("Personal Keys", Load(b).RootGroup);
            Assert.Equal("PERSONAL_ALIAS", Load(b).SecretKeyAlias);
        }

        [Fact]
        public async Task CreateApp_InEitherDatabase_UsesThatDatabasesRootGroup()
        {
            PwDatabase a = Database("Work Keys", "WORK_ALIAS", TokenA);
            PwDatabase b = Database("Personal Keys", "PERSONAL_ALIAS", TokenB);

            await new KeyService(a, () => Load(a)).CreateAppAsync(KeyServiceCreateTests.Request(), CancellationToken.None);
            await new KeyService(b, () => Load(b)).CreateAppAsync(KeyServiceCreateTests.Request(), CancellationToken.None);

            Assert.NotNull(a.RootGroup.FindCreateGroup("Work Keys", false).FindCreateGroup("com.example.app", false));
            Assert.Null(a.RootGroup.FindCreateGroup("Personal Keys", false));
            Assert.NotNull(b.RootGroup.FindCreateGroup("Personal Keys", false).FindCreateGroup("com.example.app", false));
            Assert.Null(b.RootGroup.FindCreateGroup("Work Keys", false));
        }

        [Fact]
        public void ResolveToken_UsesTheTokenEntryOfTheDatabaseItWasBuiltFor()
        {
            PwDatabase a = Database("Work Keys", "WORK_ALIAS", TokenA);
            PwDatabase b = Database("Personal Keys", "PERSONAL_ALIAS", TokenB);

            GitHubCredential forA = new ExportService(() => Load(a)).ResolveToken(a);
            GitHubCredential forB = new ExportService(() => Load(b)).ResolveToken(b);

            Assert.Equal(TokenA, forA.Token);
            Assert.Equal(TokenB, forB.Token);
        }

        [Fact]
        public void ChangingOneDatabasesSettings_DoesNotAffectTheOther()
        {
            PwDatabase a = Database("Work Keys", "WORK_ALIAS", TokenA);
            PwDatabase b = Database("Personal Keys", "PERSONAL_ALIAS", TokenB);
            b.Modified = false;

            PluginSettings changed = Load(a);
            changed.RootGroup = "Renamed";
            SettingsResolver.SaveDatabase(changed, new DatabaseSettingsStore(a));

            Assert.Equal("Renamed", Load(a).RootGroup);
            Assert.Equal("Personal Keys", Load(b).RootGroup);
            Assert.False(b.Modified);
        }
    }
}
