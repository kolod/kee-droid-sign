using System;
using System.Linq;
using System.Windows.Forms;
using KeeDroidSign.Core.GitHub;
using KeeDroidSign.Properties;
using KeeDroidSign.Services;
using KeeDroidSign.Settings;
using KeeDroidSign.Storage;
using KeeDroidSign.UI;
using KeePass.Forms;
using KeePass.Plugins;
using KeePass.UI;
using KeePassLib;
using KeePassLib.Collections;
using KeePassLib.Utility;

namespace KeeDroidSign
{
    /// <summary>KeePass plugin entry point (KeePass instantiates <c>KeeDroidSign.KeeDroidSignExt</c>).</summary>
    public sealed class KeeDroidSignExt : Plugin
    {
        private IPluginHost _host;
        private DialogTabInjector _tabs;

        /// <summary>Where KeePass's "Check for Updates" finds the current version (an asset of the latest release).</summary>
        public const string VersionFileUrl = "https://github.com/kolod/kee-droid-sign/releases/latest/download/version.txt";

        public override string UpdateUrl
        {
            get { return VersionFileUrl; }
        }

        public override bool Initialize(IPluginHost host)
        {
            if (host == null) return false;
            _host = host;
            _tabs = new DialogTabInjector();
            _tabs.Register<PwEntryForm>(Strings.TabTitle, CreateEntryTab);
            _tabs.Register<DatabaseSettingsForm>(Strings.TabTitle, CreateDatabaseSettingsTab);
            _tabs.Register<OptionsForm>(Strings.TabTitle, CreateOptionsTab);
            return true;
        }

        public override void Terminate()
        {
            if (_tabs != null) _tabs.Dispose();
            _tabs = null;
            _host = null;
        }

        public override ToolStripMenuItem GetMenuItem(PluginMenuType t)
        {
            if (t != PluginMenuType.Main) return null;

            var root = new ToolStripMenuItem(Strings.MenuRoot);
            var newKey = new ToolStripMenuItem(Strings.MenuNewKey);
            var addKey = new ToolStripMenuItem(Strings.MenuAddKey);
            newKey.Click += (s, e) => ShowNewKey();
            addKey.Click += (s, e) => ShowAddKey(null);
            root.DropDownItems.Add(newKey);
            root.DropDownItems.Add(addKey);

            root.DropDownOpening += (s, e) =>
            {
                PwDatabase db = ActiveDatabase;
                newKey.Enabled = db != null;
                addKey.Enabled = db != null && new DroidSignStore(db, LoadSettings(db)).ListApps().Count > 0;
            };
            return root;
        }

        /// <summary>
        /// The settings of one database: stored in it, or (until the user saves Database Settings)
        /// seeded from the local configuration. The automatic-save preference is always local.
        /// </summary>
        internal PluginSettings LoadSettings(PwDatabase database)
        {
            return SettingsResolver.Load(new DatabaseSettingsStore(database),
                new CustomConfigSettingsStore(_host.CustomConfig));
        }

        /// <summary>Like <see cref="LoadSettings"/> without replacing invalid values (for the editor).</summary>
        private PluginSettings LoadSettingsUnchecked(PwDatabase database)
        {
            return SettingsResolver.LoadUnchecked(new DatabaseSettingsStore(database),
                new CustomConfigSettingsStore(_host.CustomConfig));
        }

        private PwDatabase ActiveDatabase
        {
            get
            {
                PwDatabase db = _host != null && _host.MainWindow != null ? _host.MainWindow.ActiveDatabase : null;
                return db != null && db.IsOpen ? db : null;
            }
        }

        private void ShowNewKey()
        {
            PwDatabase db = ActiveDatabase;
            if (db == null) { MessageService.ShowWarning(Strings.ErrorNoDatabase); return; }

            PluginSettings settings = LoadSettings(db);
            bool exportAvailable = new ExportService(() => LoadSettings(db)).ResolveToken(db) != null;
            var form = new NewKeyForm(new KeyService(db, () => LoadSettings(db)), settings, exportAvailable, settings.DeveloperConsoleLink);
            DialogResult result = form.ShowDialog(_host.MainWindow);
            KeyEntryInfo created = form.CreatedKey;
            string addKeyTo = form.AddKeyToPackageId;
            bool export = form.ExportRequested;
            UIUtil.DestroyForm(form);

            if (result == DialogResult.OK && created != null)
            {
                // Saved first (if enabled), so the exported key is the one stored in the database.
                ShowInDatabase(db, created.Entry);
                if (export) ShowExportWizard(db, created.Entry);
            }
            else if (result == DialogResult.Retry && addKeyTo != null)
            {
                ShowAddKey(addKeyTo);
            }
        }

        /// <summary>Opens the export wizard for a key entry, as "Export to GitHub" on its DroidSign tab does.</summary>
        private void ShowExportWizard(PwDatabase db, PwEntry keyEntry)
        {
            var export = new ExportService(() => LoadSettings(db));
            GitHubCredential token = export.ResolveToken(db);
            if (token == null) { MessageService.ShowWarning(Strings.ExportDisabledToken); return; }

            KeyContext key = new DroidSignStore(db, LoadSettings(db)).ResolveKey(keyEntry);
            if (key.Problems.Count > 0) return;

            var wizard = new ExportWizardForm(key, db, () => LoadSettings(db), export, token,
                changed => _host.MainWindow.UpdateUI(false, null, false, null, false, null, true));
            wizard.ShowDialog(_host.MainWindow);
            UIUtil.DestroyForm(wizard);
        }

        private void ShowAddKey(string preselectPackageId)
        {
            PwDatabase db = ActiveDatabase;
            if (db == null) { MessageService.ShowWarning(Strings.ErrorNoDatabase); return; }

            var apps = new DroidSignStore(db, LoadSettings(db)).ListApps();
            if (apps.Count == 0) { MessageService.ShowInfo(Strings.NoAppsYet); return; }

            var form = new AddKeyForm(new KeyService(db, () => LoadSettings(db)), apps, preselectPackageId);
            DialogResult result = form.ShowDialog(_host.MainWindow);
            KeyEntryInfo created = form.CreatedKey;
            UIUtil.DestroyForm(form);

            if (result == DialogResult.OK && created != null)
                ShowInDatabase(db, created.Entry);
        }

        private Control CreateEntryTab(PwEntryForm form)
        {
            PwEntry entry = form.EntryRef;
            if (!DroidSignStore.IsKeyEntry(entry)) return null;

            PwDatabase db = _host.MainWindow.DocumentManager.FindContainerOf(entry) ?? ActiveDatabase;
            if (db == null) return null;
            // The export target lives on the keystore entry (not the one being edited): refresh the
            // main window so the database shows as modified; the user saves as usual.
            return new EntryTabControl(entry, db, () => LoadSettings(db), new ExportService(() => LoadSettings(db)),
                changed => _host.MainWindow.UpdateUI(false, null, false, null, false, null, true));
        }

        /// <summary>The DroidSign tab of File &gt; Database Settings, editing the database the dialog was opened for.</summary>
        private Control CreateDatabaseSettingsTab(DatabaseSettingsForm form)
        {
            PwDatabase db = form.DatabaseEx;
            if (db == null || !db.IsOpen) return null;

            // The editor shows stored values as they are, so a problem is visible instead of hidden.
            var tab = new DatabaseSettingsTabControl(LoadSettingsUnchecked(db), db,
                group => _host.MainWindow.UpdateUI(false, null, true, group, false, null, true));

            // KeePass applies its own part of the dialog when OK is pressed, before a failed save could
            // cancel the close, so OK stays disabled while the edited DroidSign values are invalid.
            Button ok = form.Controls.Find("m_btnOK", true).OfType<Button>().FirstOrDefault();
            if (ok != null) tab.ValidityChanged += valid => ok.Enabled = valid;

            form.FormClosing += (s, e) =>
            {
                if (form.DialogResult != DialogResult.OK) return;

                string error;
                if (!tab.TrySave(out error))
                {
                    // Only reachable if the OK button could not be found above: keep the dialog open.
                    e.Cancel = true;
                    form.DialogResult = DialogResult.None;
                    MessageService.ShowWarning(string.Format(Strings.OptionsNotSaved, error));
                    return;
                }

                // Shows the database as modified so the user saves it as usual.
                _host.MainWindow.UpdateUI(false, null, false, null, false, null, true);
            };
            return tab;
        }

        /// <summary>The DroidSign tab of Tools &gt; Options: only the per-user preferences.</summary>
        private Control CreateOptionsTab(OptionsForm form)
        {
            var local = new CustomConfigSettingsStore(_host.CustomConfig);
            var tab = new OptionsTabControl(SettingsResolver.ReadSaveAfterKeyChange(local));
            form.FormClosing += (s, e) =>
            {
                if (form.DialogResult == DialogResult.OK)
                    SettingsResolver.WriteSaveAfterKeyChange(local, tab.SaveAfterKeyChange);
            };
            return tab;
        }

        /// <summary>Shows the new key entry and, if enabled in the settings, saves the database.</summary>
        private void ShowInDatabase(PwDatabase db, PwEntry entry)
        {
            _host.MainWindow.UpdateUI(false, null, true, entry.ParentGroup, true, null, true);
            var list = new PwObjectList<PwEntry>();
            list.Add(entry);
            _host.MainWindow.SelectEntries(list, true, true);
            _host.MainWindow.EnsureVisibleEntry(entry.Uuid);

            // KeePass's own save (public for plugins): synchronization, triggers and error messages
            // behave exactly like File > Save.
            if (LoadSettings(db).SaveAfterKeyChange)
                _host.MainWindow.SaveDatabase(db, null);
        }
    }
}
