using KeeDroidSign.Settings;
using KeePassLib;
using Xunit;

namespace KeeDroidSign.Tests.Settings
{
    public class DatabaseSettingsStoreTests
    {
        [Fact]
        public void Set_StoresUnderThePrefixInCustomData()
        {
            var db = new PwDatabase();
            new DatabaseSettingsStore(db).Set("RootGroup", "Android Keys");

            Assert.Equal("Android Keys", db.CustomData.Get("DroidSign.RootGroup"));
            Assert.Equal("Android Keys", new DatabaseSettingsStore(db).Get("RootGroup"));
        }

        [Fact]
        public void Get_MissingKey_IsNull()
        {
            Assert.Null(new DatabaseSettingsStore(new PwDatabase()).Get("RootGroup"));
        }

        [Fact]
        public void Set_ChangedValue_MarksDatabaseModified()
        {
            var db = new PwDatabase();
            db.Modified = false;

            new DatabaseSettingsStore(db).Set("KeySize", "3072");

            Assert.True(db.Modified);
        }

        [Fact]
        public void Set_EqualValue_DoesNotMarkModified()
        {
            var db = new PwDatabase();
            var store = new DatabaseSettingsStore(db);
            store.Set("KeySize", "3072");
            db.Modified = false;

            store.Set("KeySize", "3072");

            Assert.False(db.Modified);
        }

        [Fact]
        public void Get_ReadsConsoleAddressWrittenByRelease112()
        {
            var db = new PwDatabase();
            db.CustomData.Set("DroidSign.DeveloperConsoleUrl", "https://play.google.com/console/u/0/developers/1");

            Assert.Equal("https://play.google.com/console/u/0/developers/1",
                new DatabaseSettingsStore(db).Get("DeveloperConsoleUrl"));
        }
    }
}
