using System;
using System.Drawing;
using System.Windows.Forms;
using KeeDroidSign.Properties;
using KeeDroidSign.Storage;

namespace KeeDroidSign.UI
{
    /// <summary>
    /// Asks for the address of the user's Android Developer Console account (File > Database Settings >
    /// DroidSign > General > Change). A wide box, because these addresses are long.
    /// </summary>
    internal sealed class ConsoleUrlForm : HeaderedForm
    {
        private readonly TextBox _url = new TextBox();
        private readonly Label _error = new Label { AutoSize = true, ForeColor = Color.Firebrick };
        private readonly Button _ok = FormLayout.CreateButton(Strings.ButtonOk);
        private readonly Button _cancel = FormLayout.CreateButton(Strings.ButtonCancel);

        /// <param name="current">The address now stored, or empty.</param>
        public ConsoleUrlForm(string current)
            : base(Strings.ConsoleUrlTitle, 600, 250)
        {
            SetHeader(Strings.ConsoleUrlTitle, Strings.ConsoleUrlInfo);

            _url.Text = current ?? string.Empty;
            _error.MaximumSize = new Size(TextWidth, 0);
            TableLayoutPanel grid = Grid();
            // The label above a field that fills the width: these addresses are long.
            FormLayout.AddStacked(grid, Strings.OptionsConsoleUrl, _url, true);
            FormLayout.AddRow(grid, string.Empty, _error);
            Content.Controls.Add(grid);

            _ok.Click += OnOk;
            _cancel.DialogResult = DialogResult.Cancel;
            LayOut(_cancel, _ok);
            AcceptButton = _ok;
            CancelButton = _cancel;
        }

        /// <summary>The trimmed address (empty = use the general Play Console), set when the dialog closes with OK.</summary>
        public string Url { get; private set; }

        private void OnOk(object sender, EventArgs e)
        {
            string url = _url.Text.Trim();
            if (!ConsoleLink.IsValid(url))
            {
                _error.Text = Strings.ErrorConsoleUrl;
                return;
            }
            Url = url;
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
