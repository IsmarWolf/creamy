using System.Diagnostics;

namespace Creamy;

/// <summary>
/// Explains the difference between "the game thinks I own it" and "the files exist",
/// because that is the one limitation people blame the tool for.
/// </summary>
internal sealed class DlcHelpForm : Form
{
    private const string CommandTemplate = "download_depot <dlc_app_id> <depot_id>";

    private readonly GameEntry _game;
    private readonly TextBox _command = new();
    private readonly Label _status = new();

    public DlcHelpForm(GameEntry game)
    {
        _game = game;

        Text = $"DLC files - {game.Name}";
        AutoScaleMode = AutoScaleMode.Dpi;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.SizableToolWindow;
        MinimizeBox = false;
        ShowInTaskbar = false;
        Font = new Font("Segoe UI", 9F);
        BackColor = Color.FromArgb(24, 26, 32);
        ForeColor = Color.Gainsboro;
        ClientSize = new Size(672, 500);
        MinimumSize = new Size(580, 440);

        BuildUi();
    }

    private void BuildUi()
    {
        TableLayoutPanel root = new()
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            BackColor = Color.FromArgb(24, 26, 32),
            Padding = new Padding(18, 14, 18, 14)
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 50F));

        root.Controls.Add(new Label
        {
            Text = "Some DLCs don't appear",
            Font = new Font("Segoe UI Semibold", 14F),
            ForeColor = Color.White,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        }, 0, 0);

        root.Controls.Add(new Label
        {
            Dock = DockStyle.Fill,
            AutoSize = false,
            ForeColor = Color.FromArgb(178, 184, 198),
            Text =
                "An unlocker only answers one question: \"do I own this DLC?\" It does not install the DLC files." +
                Environment.NewLine + Environment.NewLine +
                "Many older games ship all their DLC inside the base install, so unlocking is enough. Some games " +
                "download DLC from their own servers once ownership is reported, and those usually work too." +
                Environment.NewLine + Environment.NewLine +
                "But many modern games - Beat Saber included - keep each DLC in a separate Steam depot. Steam " +
                "only downloads that depot for owners, so the game reports the DLC as owned but has no files to " +
                "load. Creamy cannot invent those files." +
                Environment.NewLine + Environment.NewLine +
                "What you can do:" + Environment.NewLine +
                "  -  Buy the DLC. That is the only reliable way to get the official content." + Environment.NewLine +
                "  -  Use community maps (for Beat Saber: BeatSaver with BSManager or ModAssistant)." + Environment.NewLine +
                "  -  Advanced: download the DLC's depot with the Steam console, then copy it in."
        }, 0, 1);

        TableLayoutPanel commandRow = new()
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.FromArgb(24, 26, 32)
        };
        commandRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        commandRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        _command.Dock = DockStyle.Fill;
        _command.ReadOnly = true;
        _command.BorderStyle = BorderStyle.FixedSingle;
        _command.BackColor = Color.FromArgb(30, 33, 41);
        _command.ForeColor = Color.Gainsboro;
        _command.Font = new Font("Consolas", 9.5F);
        _command.Text = CommandTemplate;
        _command.Margin = new Padding(0, 4, 0, 4);

        Button copy = new()
        {
            Text = "Copy",
            AutoSize = true,
            Padding = new Padding(10, 3, 10, 3),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(52, 56, 68),
            ForeColor = Color.White,
            UseVisualStyleBackColor = false,
            Cursor = Cursors.Hand,
            Margin = new Padding(8, 4, 0, 4)
        };
        copy.FlatAppearance.BorderSize = 0;
        copy.Click += (_, _) => CopyCommand();

        commandRow.Controls.Add(_command, 0, 0);
        commandRow.Controls.Add(copy, 1, 0);
        root.Controls.Add(commandRow, 0, 2);

        root.Controls.Add(new Label
        {
            Dock = DockStyle.Fill,
            AutoSize = false,
            ForeColor = Color.FromArgb(150, 156, 172),
            AutoEllipsis = true,
            Text = "Find the DLC's app and depot IDs on SteamDB. Steam may refuse a depot you don't own."
        }, 0, 3);

        Button steamDb = MakeButton("SteamDB DLC list", true);
        steamDb.Click += (_, _) => OpenLink($"https://steamdb.info/app/{_game.AppId}/dlc/");

        Button steamConsole = MakeButton("Open Steam console", false);
        steamConsole.Click += (_, _) => OpenLink("steam://open/console");

        Button close = MakeButton("Close", false);
        close.Click += (_, _) => Close();

        _status.Dock = DockStyle.Fill;
        _status.TextAlign = ContentAlignment.MiddleLeft;
        _status.ForeColor = Color.FromArgb(150, 156, 172);
        _status.AutoEllipsis = true;

        FlowLayoutPanel actions = new()
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            AutoSize = true
        };
        actions.Controls.Add(close);
        actions.Controls.Add(steamConsole);
        actions.Controls.Add(steamDb);

        TableLayoutPanel footer = new()
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.FromArgb(24, 26, 32)
        };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        footer.Controls.Add(_status, 0, 0);
        footer.Controls.Add(actions, 1, 0);

        root.Controls.Add(footer, 0, 4);
        Controls.Add(root);

        ActiveControl = steamDb;
    }

    private static Button MakeButton(string text, bool accent)
    {
        Button button = new()
        {
            Text = text,
            AutoSize = true,
            Padding = new Padding(10, 4, 10, 4),
            FlatStyle = FlatStyle.Flat,
            BackColor = accent ? Color.FromArgb(226, 74, 54) : Color.FromArgb(52, 56, 68),
            ForeColor = Color.White,
            UseVisualStyleBackColor = false,
            Cursor = Cursors.Hand,
            Margin = new Padding(6, 0, 0, 0)
        };
        button.FlatAppearance.BorderSize = 0;
        return button;
    }

    private void CopyCommand()
    {
        try
        {
            Clipboard.SetText(_command.Text);
            _status.Text = "Copied. Put the DLC's app id and depot id in place of the placeholders.";
        }
        catch
        {
            _status.Text = "Could not access the clipboard. Select the text and copy it manually.";
            _command.Focus();
            _command.SelectAll();
        }
    }

    private void OpenLink(string target)
    {
        try
        {
            Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Creamy", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
