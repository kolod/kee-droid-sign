using KeeDroidSign.Settings;
using KeeDroidSign.Tests.Support;
using KeeDroidSign.UI;
using Xunit;

namespace KeeDroidSign.Tests.UI
{
    public class DatabaseSettingsTabControlTests
    {
        [Fact]
        public void TrySave_ValidUntouched_StoresTheSeededValuesAndMarksTheDatabase()
        {
            var db = TestDatabase.Create();
            var store = new DatabaseSettingsStore(db);
            using (var tab = new DatabaseSettingsTabControl(new PluginSettings(), db, null))
            {
                string error;
                Assert.True(tab.TrySave(out error));

                Assert.Null(error);
                Assert.True(SettingsResolver.HasStoredSettings(store));
                Assert.True(db.Modified);
            }
        }

        [Fact]
        public void TrySave_InvalidAndUntouched_LeavesTheDatabaseAloneAndDoesNotBlockOk()
        {
            var db = TestDatabase.Create();
            var bad = new PluginSettings { RootGroup = "a/b" };
            using (var tab = new DatabaseSettingsTabControl(bad, db, null))
            {
                string error;
                Assert.True(tab.TrySave(out error));

                Assert.False(SettingsResolver.HasStoredSettings(new DatabaseSettingsStore(db)));
                Assert.False(db.Modified);
            }
        }

        [Fact]
        public void TrySave_KeepsTheStoredDeveloperConsoleAddress()
        {
            var db = TestDatabase.Create();
            var settings = new PluginSettings { DeveloperConsoleUrl = "https://play.google.com/console/u/0/developers/7" };
            using (var tab = new DatabaseSettingsTabControl(settings, db, null))
            {
                string error;
                Assert.True(tab.TrySave(out error));

                Assert.Equal("https://play.google.com/console/u/0/developers/7",
                    new DatabaseSettingsStore(db).Get("DeveloperConsoleUrl"));
            }
        }
    }
}
