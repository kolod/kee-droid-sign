using System.Threading;
using System.Threading.Tasks;
using KeeDroidSign.Services;
using KeeDroidSign.Settings;
using KeeDroidSign.Storage;
using KeeDroidSign.Tests.Settings;
using KeeDroidSign.Tests.Support;
using KeePassLib;
using Xunit;

namespace KeeDroidSign.Tests.Services
{
    /// <summary>User Story 1: operations use the settings stored in the database they work on.</summary>
    public class KeyServiceSettingsSourceTests
    {
        internal static void Store(PwDatabase db, string rootGroup, int passwordLength)
        {
            PluginSettings s = KeyServiceCreateTests.FastSettings();
            s.RootGroup = rootGroup;
            s.PasswordLength = passwordLength;
            s.DeveloperConsoleUrl = "https://play.google.com/console/u/0/developers/" + rootGroup.Length;
            SettingsResolver.SaveDatabase(s, new DatabaseSettingsStore(db));
        }

        internal static PluginSettings Load(PwDatabase db)
        {
            // An empty local configuration: everything must come from the database.
            return SettingsResolver.Load(new DatabaseSettingsStore(db), new PluginSettingsTests.DictionaryStore());
        }

        [Fact]
        public async Task CreateApp_UsesTheStoredRootGroupAndPasswordLength()
        {
            PwDatabase db = TestDatabase.Create();
            Store(db, "Android Keys", 24);
            var service = new KeyService(db, () => Load(db));

            await service.CreateAppAsync(KeyServiceCreateTests.Request(), CancellationToken.None);

            PwGroup root = db.RootGroup.FindCreateGroup("Android Keys", false);
            Assert.NotNull(root);
            Assert.NotNull(root.FindCreateGroup("com.example.app", false));
            Assert.Null(db.RootGroup.FindCreateGroup("DroidSign", false));
            Assert.Equal(24, new DroidSignStore(db, Load(db)).FindApp("com.example.app").StorePassword.Length);
        }

        [Fact]
        public void Load_ReturnsTheStoredConsoleAddress()
        {
            PwDatabase db = TestDatabase.Create();
            Store(db, "Android Keys", 24);

            Assert.Equal("https://play.google.com/console/u/0/developers/12", Load(db).DeveloperConsoleLink);
        }
    }
}
