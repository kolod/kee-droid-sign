using System.Drawing;
using System.Windows.Forms;
using KeeDroidSign.Properties;

namespace KeeDroidSign.UI
{
    /// <summary>
    /// "DroidSign" tab in KeePass's Options dialog: only the preferences of the person using KeePass.
    /// Everything that belongs to a database is edited in Database Settings (spec 006).
    /// </summary>
    internal sealed class OptionsTabControl : UserControl
    {
        private readonly CheckBox _saveAfterKeyChange = new CheckBox { AutoSize = true };

        /// <param name="saveAfterKeyChange">Current value of the automatic-save preference.</param>
        public OptionsTabControl(bool saveAfterKeyChange)
        {
            _saveAfterKeyChange.Text = Strings.OptionsSaveAfterKeyChange;
            _saveAfterKeyChange.Checked = saveAfterKeyChange;

            TableLayoutPanel grid = FormLayout.CreateGrid();
            grid.Dock = DockStyle.Top;
            FormLayout.AddRow(grid, string.Empty, _saveAfterKeyChange);
            FormLayout.AddNote(grid, Strings.OptionsDatabaseSettingsPointer);
            Controls.Add(grid);
        }

        public bool SaveAfterKeyChange
        {
            get { return _saveAfterKeyChange.Checked; }
        }
    }
}
