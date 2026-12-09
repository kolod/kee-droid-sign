using System.Linq;
using System.Windows.Forms;
using KeeDroidSign.UI;
using KeePass.Forms;
using KeePassLib;
using Xunit;

namespace KeeDroidSign.Tests.UI
{
    /// <summary>
    /// Guards the one non-API assumption of the tab injection (research R3): KeePass's entry and
    /// Options and Database Settings dialogs contain a TabControl named "m_tabMain".
    /// </summary>
    public class KeePassDialogShapeTests
    {
        [Fact]
        public void EntryDialog_HasMainTabControl()
        {
            using (var form = new PwEntryForm())
                Assert.Single(form.Controls.Find("m_tabMain", true).OfType<TabControl>());
        }

        [Fact]
        public void OptionsDialog_HasMainTabControl()
        {
            using (var form = new OptionsForm())
                Assert.Single(form.Controls.Find("m_tabMain", true).OfType<TabControl>());
        }

        [Fact]
        public void DatabaseSettingsDialog_HasMainTabControlAndExposesItsDatabase()
        {
            using (var form = new DatabaseSettingsForm())
            {
                Assert.Single(form.Controls.Find("m_tabMain", true).OfType<TabControl>());

                // The plugin reads the database the dialog was opened for from this property.
                var property = typeof(DatabaseSettingsForm).GetProperty("DatabaseEx");
                Assert.NotNull(property);
                Assert.Equal(typeof(KeePassLib.PwDatabase), property.PropertyType);
            }
        }

        [Fact]
        public void DatabaseSettingsDialog_TabFactoryAlreadySeesTheDatabase()
        {
            // KeePass calls InitEx before showing the dialog and announces the window (which makes
            // the injector build the tab) from the form's Load handler, which throws without a database.
            PwDatabase db = new PwDatabase();
            using (var form = new DatabaseSettingsForm())
            {
                form.InitEx(false, db);
                PwDatabase seen = null;
                var injector = new DialogTabInjector();
                injector.Register<DatabaseSettingsForm>("DroidSign", f => { seen = f.DatabaseEx; return new Panel(); });

                injector.Inject(form);

                Assert.Same(db, seen);
                Assert.Contains(form.Controls.Find("m_tabMain", true).OfType<TabControl>().Single().TabPages.Cast<TabPage>(),
                    page => page.Text == "DroidSign");
                Assert.NotNull(form.Controls.Find("m_btnOK", true).OfType<Button>().FirstOrDefault());
            }
        }
    }
}
