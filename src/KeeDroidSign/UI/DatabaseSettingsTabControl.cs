using System;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using KeeDroidSign.Properties;
using KeeDroidSign.Settings;
using KeeDroidSign.Storage;
using KeePassLib;
using KeePassLib.Utility;

namespace KeeDroidSign.UI
{
    /// <summary>
    /// "DroidSign" tab in KeePass's Database Settings dialog: the settings that belong to one
    /// database, stored in that database (spec 006).
    /// </summary>
    internal sealed class DatabaseSettingsTabControl : UserControl
    {
        private readonly PluginSettings _settings;
        private readonly PwDatabase _database;
        private readonly Action<PwGroup> _groupCreated;

        private readonly ComboBox _rootGroup = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 180 };
        private readonly Button _createGroup = FormLayout.CreateButton(Strings.ButtonCreateGroup);
        private readonly Label _tokenEntry = new Label { AutoSize = true, MaximumSize = new Size(200, 0), Margin = new Padding(3, 6, 3, 3) };
        private readonly ComboBox _keySize = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly NumericUpDown _validity = new NumericUpDown { Minimum = 25, Maximum = 100 };
        private readonly NumericUpDown _passwordLength = new NumericUpDown { Minimum = 8, Maximum = 128 };
        private readonly TextBox _secretKeystore = new TextBox { Width = 260 };
        private readonly TextBox _secretStorePassword = new TextBox { Width = 260 };
        private readonly TextBox _secretKeyAlias = new TextBox { Width = 260 };
        private readonly TextBox _secretKeyPassword = new TextBox { Width = 260 };
        private readonly TextBox _defaultCommonName = new TextBox { Width = 260 };
        private readonly TextBox _defaultOrgUnit = new TextBox { Width = 260 };
        private readonly TextBox _defaultOrganization = new TextBox { Width = 260 };
        private readonly TextBox _defaultLocality = new TextBox { Width = 260 };
        private readonly TextBox _defaultState = new TextBox { Width = 260 };
        private readonly TextBox _defaultCountry = new TextBox { MaxLength = 2, CharacterCasing = CharacterCasing.Upper, Width = 40 };
        private readonly TextBox _defaultGitHubOwner = new TextBox { Width = 260 };
        private readonly LinkLabel _consoleLink = new LinkLabel { AutoSize = true, MaximumSize = new Size(210, 0), Margin = new Padding(3, 6, 3, 3) };
        private readonly ToolTip _consoleTip = new ToolTip();
        private string _consoleUrl;
        private readonly TextBox _environment = new TextBox { Width = 260 };
        private readonly Label _note = new Label { AutoSize = true, MaximumSize = new Size(520, 0), Padding = new Padding(4, 4, 4, 2) };
        private readonly Label _error = new Label { AutoSize = true, MaximumSize = new Size(520, 0), ForeColor = Color.Firebrick };

        private string _tokenUuid;
        private bool _edited;

        /// <param name="settings">Current settings of the database, shown in the tab.</param>
        /// <param name="database">The database the settings belong to (and whose groups and entries are offered).</param>
        /// <param name="groupCreated">Called after "Create group" added a group (to refresh KeePass).</param>
        public DatabaseSettingsTabControl(PluginSettings settings, PwDatabase database, Action<PwGroup> groupCreated)
        {
            if (database == null) throw new ArgumentNullException("database");
            PwDatabase activeDatabase = database;
            _settings = settings;
            _database = database;
            _groupCreated = groupCreated;
            _rootGroup.Items.AddRange(RootGroups.ListNames(activeDatabase).Cast<object>().ToArray());
            _createGroup.Click += OnCreateGroup;
            var groupRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            groupRow.Controls.AddRange(new Control[] { _rootGroup, _createGroup });

            var select = FormLayout.CreateButton(Strings.ButtonSelect);
            var clear = FormLayout.CreateButton(Strings.ButtonClear);
            select.Click += OnSelectToken;
            clear.Click += (s, e) => { _tokenUuid = string.Empty; _edited = true; ShowToken(); };
            var tokenRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            tokenRow.Controls.AddRange(new Control[] { _tokenEntry, select, clear });

            var changeConsole = FormLayout.CreateButton(Strings.ButtonChange);
            changeConsole.Click += OnChangeConsoleUrl;
            _consoleLink.LinkClicked += OnConsoleLinkClicked;
            var consoleRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            consoleRow.Controls.AddRange(new Control[] { _consoleLink, changeConsole });

            // Inner tabs, so each fits the fixed-size Database Settings dialog without scrolling.
            TableLayoutPanel general = FormLayout.CreateGrid();
            FormLayout.AddSection(general, Strings.OptionsSectionDatabase);
            FormLayout.AddRow(general, Strings.OptionsRootGroup, groupRow).Anchor = AnchorStyles.Left;
            FormLayout.AddSection(general, Strings.OptionsSectionConsole);
            FormLayout.AddRow(general, Strings.OptionsConsoleUrl, consoleRow).Anchor = AnchorStyles.Left;
            FormLayout.AddNote(general, Strings.OptionsConsoleUrlHint);

            TableLayoutPanel gitHub = FormLayout.CreateGrid();
            // One column (label above the field): the token row with its buttons needs the full width.
            FormLayout.AddStacked(gitHub, Strings.OptionsTokenEntry, tokenRow, false);
            FormLayout.AddNote(gitHub, Strings.OptionsTokenInfo);
            FormLayout.AddStacked(gitHub, Strings.LabelGitHubEnvironment, _environment, false);
            FormLayout.AddNote(gitHub, Strings.GitHubEnvironmentHint);

            TableLayoutPanel newKeys = FormLayout.CreateGrid();
            FormLayout.AddNote(newKeys, Strings.OptionsNewKeysInfo);
            FormLayout.AddRow(newKeys, Strings.OptionsGitHubOwner, _defaultGitHubOwner).Anchor = AnchorStyles.Left;
            FormLayout.AddNote(newKeys, Strings.OptionsGitHubOwnerHint);
            FormLayout.AddSection(newKeys, Strings.SectionKey);
            FormLayout.AddRow(newKeys, Strings.LabelKeySize, _keySize).Anchor = AnchorStyles.Left;
            FormLayout.AddRow(newKeys, Strings.LabelValidity, _validity).Anchor = AnchorStyles.Left;
            FormLayout.AddRow(newKeys, Strings.OptionsPasswordLength, _passwordLength).Anchor = AnchorStyles.Left;

            // No heading or intro here: the tab title says it, and the space is needed for the fields.
            TableLayoutPanel owner = FormLayout.CreateGrid();
            FormLayout.AddRow(owner, Strings.LabelCommonName, _defaultCommonName).Anchor = AnchorStyles.Left;
            FormLayout.AddNote(owner, Strings.OptionsDefaultCommonNameHint);
            FormLayout.AddRow(owner, Strings.LabelOrgUnit, _defaultOrgUnit).Anchor = AnchorStyles.Left;
            FormLayout.AddRow(owner, Strings.LabelOrganization, _defaultOrganization).Anchor = AnchorStyles.Left;
            FormLayout.AddRow(owner, Strings.LabelLocality, _defaultLocality).Anchor = AnchorStyles.Left;
            FormLayout.AddRow(owner, Strings.LabelState, _defaultState).Anchor = AnchorStyles.Left;
            FormLayout.AddRow(owner, Strings.LabelCountry, _defaultCountry).Anchor = AnchorStyles.Left;

            TableLayoutPanel secrets = FormLayout.CreateGrid();
            FormLayout.AddNote(secrets, Strings.OptionsSecretsInfo);
            FormLayout.AddRow(secrets, Strings.OptionsSecretKeystore, _secretKeystore).Anchor = AnchorStyles.Left;
            FormLayout.AddRow(secrets, Strings.OptionsSecretStorePassword, _secretStorePassword).Anchor = AnchorStyles.Left;
            FormLayout.AddRow(secrets, Strings.OptionsSecretKeyAlias, _secretKeyAlias).Anchor = AnchorStyles.Left;
            FormLayout.AddRow(secrets, Strings.OptionsSecretKeyPassword, _secretKeyPassword).Anchor = AnchorStyles.Left;

            var tabs = new TabControl { Dock = DockStyle.Fill };
            tabs.TabPages.Add(InnerPage(Strings.OptionsTabGeneral, general));
            tabs.TabPages.Add(InnerPage(Strings.OptionsSectionGitHub, gitHub));
            tabs.TabPages.Add(InnerPage(Strings.OptionsTabNewKeys, newKeys));
            tabs.TabPages.Add(InnerPage(Strings.SectionOwner, owner));
            tabs.TabPages.Add(InnerPage(Strings.OptionsTabSecrets, secrets));

            // Validation errors stay visible below the inner tabs, whichever tab is open.
            _error.Dock = DockStyle.Bottom;
            _error.Padding = new Padding(4, 6, 4, 2);
            Controls.Add(tabs);
            Controls.Add(_error);
            _note.Dock = DockStyle.Top;
            Controls.Add(_note);

            _keySize.Items.AddRange(new object[] { 2048, 3072, 4096 });
            // The configured group may not exist yet (it is created with the first key): keep it selectable.
            if (!_rootGroup.Items.Contains(settings.RootGroup)) _rootGroup.Items.Insert(0, settings.RootGroup);
            _rootGroup.SelectedItem = settings.RootGroup;
            _tokenUuid = settings.TokenEntryUuid;
            _keySize.SelectedItem = settings.KeySize;
            if (_keySize.SelectedIndex < 0) _keySize.SelectedItem = 4096;
            _validity.Value = Math.Max(_validity.Minimum, Math.Min(_validity.Maximum, settings.ValidityYears));
            _passwordLength.Value = Math.Max(_passwordLength.Minimum, Math.Min(_passwordLength.Maximum, settings.PasswordLength));
            _secretKeystore.Text = settings.SecretKeystoreBase64;
            _secretStorePassword.Text = settings.SecretStorePassword;
            _secretKeyAlias.Text = settings.SecretKeyAlias;
            _secretKeyPassword.Text = settings.SecretKeyPassword;
            _defaultCommonName.Text = settings.DefaultCommonName;
            _defaultOrgUnit.Text = settings.DefaultOrganizationalUnit;
            _defaultOrganization.Text = settings.DefaultOrganization;
            _defaultLocality.Text = settings.DefaultLocality;
            _defaultState.Text = settings.DefaultState;
            _defaultCountry.Text = settings.DefaultCountry;
            _defaultGitHubOwner.Text = settings.DefaultGitHubOwner;
            _consoleUrl = settings.DeveloperConsoleUrl ?? string.Empty;
            ShowConsoleUrl();
            _environment.Text = settings.DefaultEnvironment;
            ShowToken();

            // Settings that are already stored may not validate (edited by hand, or by a newer plugin).
            _note.Text = Strings.DatabaseSettingsNote;
            if (!SettingsResolver.HasStoredSettings(new DatabaseSettingsStore(database)))
                _note.Text += " " + Strings.DatabaseSettingsNotStored;
            try
            {
                settings.Validate();
            }
            catch (ArgumentException ex)
            {
                _error.Text = ex.Message;
            }

            WatchEdits(this);
            _pages = tabs;
        }

        private readonly TabControl _pages;

        protected override void Dispose(bool disposing)
        {
            if (disposing) _consoleTip.Dispose();
            base.Dispose(disposing);
        }

        /// <summary>Wraps every note to the width that is actually available, so none is clipped.</summary>
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (_pages == null) return;

            int width = Math.Max(240, ClientSize.Width - 48);
            _note.MaximumSize = new Size(width, 0);
            _error.MaximumSize = new Size(width, 0);
            foreach (TabPage page in _pages.TabPages)
                foreach (Control grid in page.Controls)
                    foreach (Label note in grid.Controls.OfType<Label>().Where(l => l.ForeColor == SystemColors.GrayText))
                        note.MaximumSize = new Size(width, 0);
        }

        /// <summary>
        /// Raised after every edit with whether the inputs are valid, so the dialog can keep OK
        /// disabled while they are not (KeePass applies its own part of the dialog when OK is
        /// pressed, before a failed save could cancel it).
        /// </summary>
        public event Action<bool> ValidityChanged;

        private void WatchEdits(Control root)
        {
            foreach (Control child in root.Controls)
            {
                if (child is TextBox) child.TextChanged += OnEdited;
                else if (child is ComboBox) ((ComboBox)child).SelectedIndexChanged += OnEdited;
                else if (child is NumericUpDown) ((NumericUpDown)child).ValueChanged += OnEdited;
                WatchEdits(child);
            }
        }

        private void OnEdited(object sender, EventArgs e)
        {
            _edited = true;
            string error;
            bool valid = TryBuild(out error) != null;
            if (ValidityChanged != null) ValidityChanged(valid);
        }

        private static TabPage InnerPage(string text, TableLayoutPanel grid)
        {
            grid.Dock = DockStyle.Top;
            var page = new TabPage(text) { UseVisualStyleBackColor = true, AutoScroll = true };
            page.Controls.Add(grid);
            return page;
        }

        /// <summary>Asks for a name, creates the first-level group and selects it.</summary>
        private void OnCreateGroup(object sender, EventArgs e)
        {
            string name;
            using (var dialog = new GroupNameForm(_database))
            {
                if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
                name = dialog.GroupName;
            }
            try
            {
                PwGroup group = RootGroups.Create(_database, name);
                if (!_rootGroup.Items.Contains(group.Name)) _rootGroup.Items.Add(group.Name);
                _rootGroup.SelectedItem = group.Name;
                _error.Text = string.Empty;
                if (_groupCreated != null) _groupCreated(group);
            }
            catch (Exception ex)
            {
                _error.Text = ErrorText.For(ex);
            }
        }

        /// <summary>Copies the inputs into a validated settings object, or returns an error message.</summary>
        public PluginSettings TryBuild(out string error)
        {
            PluginSettings result = _settings.Clone();
            result.RootGroup = _rootGroup.SelectedItem as string ?? _settings.RootGroup;
            result.TokenEntryUuid = _tokenUuid ?? string.Empty;
            result.KeySize = (int)_keySize.SelectedItem;
            result.ValidityYears = (int)_validity.Value;
            result.PasswordLength = (int)_passwordLength.Value;
            result.SecretKeystoreBase64 = _secretKeystore.Text.Trim();
            result.SecretStorePassword = _secretStorePassword.Text.Trim();
            result.SecretKeyAlias = _secretKeyAlias.Text.Trim();
            result.SecretKeyPassword = _secretKeyPassword.Text.Trim();
            result.DefaultCommonName = _defaultCommonName.Text.Trim();
            result.DefaultOrganizationalUnit = _defaultOrgUnit.Text.Trim();
            result.DefaultOrganization = _defaultOrganization.Text.Trim();
            result.DefaultLocality = _defaultLocality.Text.Trim();
            result.DefaultState = _defaultState.Text.Trim();
            result.DefaultCountry = _defaultCountry.Text.Trim();
            result.DefaultGitHubOwner = _defaultGitHubOwner.Text.Trim();
            result.DefaultEnvironment = _environment.Text.Trim();
            result.DeveloperConsoleUrl = _consoleUrl;

            try
            {
                result.Validate();
                error = null;
                _error.Text = string.Empty;
                return result;
            }
            catch (ArgumentException ex)
            {
                error = ex.Message;
                _error.Text = ex.Message;
                return null;
            }
        }

        /// <summary>
        /// Validates the inputs and stores them in the database (marking it modified if anything
        /// changed); on failure nothing is stored and <paramref name="error"/> says why.
        /// </summary>
        public bool TrySave(out string error)
        {
            PluginSettings result = TryBuild(out error);
            if (result == null)
            {
                // Untouched values that were already invalid (hand-edited database): nothing the
                // user did, so do not stand in the way of the rest of the dialog; operations
                // replace invalid values with defaults anyway.
                if (_edited) return false;
                error = null;
                return true;
            }

            SettingsResolver.SaveDatabase(result, new DatabaseSettingsStore(_database));
            return true;
        }

        /// <summary>
        /// Shows the same link as the last step of the New signing key wizard, to test the address
        /// right away; the address itself is the tooltip. A stored address that is not an https://
        /// URL (hand-edited database) is shown as text and is not clickable.
        /// </summary>
        private void ShowConsoleUrl()
        {
            string address = _consoleUrl.Length > 0 ? _consoleUrl : ConsoleLink.Default;
            bool valid = ConsoleLink.IsValid(_consoleUrl);
            _consoleLink.Text = valid ? Strings.LinkDeveloperConsole : address;
            _consoleLink.Links.Clear();
            if (valid) _consoleLink.Links.Add(0, _consoleLink.Text.Length, address);
            _consoleTip.SetToolTip(_consoleLink, address);
        }

        private void OnChangeConsoleUrl(object sender, EventArgs e)
        {
            using (var dialog = new ConsoleUrlForm(_consoleUrl))
            {
                if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;

                _consoleUrl = dialog.Url;
                _edited = true;
                ShowConsoleUrl();
                _error.Text = string.Empty;
            }
        }

        private void OnConsoleLinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            var url = e.Link.LinkData as string;
            if (url == null) return;
            try
            {
                // Shell execute opens the URL in the system's default browser.
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
                e.Link.Visited = true;
            }
            catch (Exception ex)
            {
                _error.Text = string.Format(Strings.ErrorOpenBrowser, ex.Message);
            }
        }

        private void OnSelectToken(object sender, EventArgs e)
        {
            using (var picker = new EntryPickerForm(_database))
            {
                if (picker.ShowDialog(FindForm()) == DialogResult.OK && picker.SelectedUuid != null)
                {
                    _tokenUuid = picker.SelectedUuid.ToHexString();
                    _edited = true;
                    ShowToken();
                }
            }
        }

        private void ShowToken()
        {
            if (string.IsNullOrEmpty(_tokenUuid))
            {
                _tokenEntry.Text = Strings.OptionsTokenNotSelected;
                return;
            }

            PwEntry entry = null;
            try
            {
                if (_database != null)
                    entry = _database.RootGroup.FindEntry(new PwUuid(MemUtil.HexStringToByteArray(_tokenUuid)), true);
            }
            catch (ArgumentException)
            {
                entry = null;
            }

            _tokenEntry.Text = entry == null
                ? Strings.OptionsTokenNotFound
                : entry.Strings.ReadSafe(PwDefs.TitleField) + " (" +
                  (entry.ParentGroup != null ? entry.ParentGroup.GetFullPath(" / ", false) : string.Empty) + ")";
        }
    }
}
