using System.Diagnostics;

namespace Creamy;

internal sealed class MainForm : Form
{
    private readonly ListView _games = new();
    private readonly TextBox _filter = new();
    private readonly Label _empty = new();
    private readonly Button _refreshButton = new();
    private readonly Button _installButton = new();
    private readonly Button _uninstallButton = new();
    private readonly Button _folderButton = new();
    private readonly Button _backupButton = new();
    private readonly Button _dlcButton = new();
    private readonly Label _status = new();
    private List<GameEntry> _allGames = [];
    private bool _busy;

    public MainForm()
    {
        Text = "Creamy - DLC unlocker for offline Steam games";
        AutoScaleMode = AutoScaleMode.Dpi;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9F);
        BackColor = Color.FromArgb(24, 26, 32);
        ForeColor = Color.Gainsboro;
        MinimumSize = new Size(780, 480);
        KeyPreview = true;

        Rectangle work = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1000, 640);
        Size = new Size(Math.Min(1000, work.Width - 80), Math.Min(660, work.Height - 80));

        BuildUi();

        KeyDown += OnKeyDown;
        Shown += async (_, _) => await RefreshAsync();
    }

    private void BuildUi()
    {
        TableLayoutPanel root = new()
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            BackColor = Color.FromArgb(24, 26, 32)
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 86F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));

        root.Controls.Add(BuildHeader(), 0, 0);
        root.Controls.Add(BuildFilterBar(), 0, 1);
        root.Controls.Add(BuildGameList(), 0, 2);
        root.Controls.Add(BuildFooter(), 0, 3);

        Controls.Add(root);
    }

    private Control BuildHeader()
    {
        TableLayoutPanel header = new()
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.FromArgb(18, 20, 26),
            Padding = new Padding(18, 10, 18, 6)
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        header.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
        header.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        header.Controls.Add(new Label
        {
            Text = "Creamy",
            Font = new Font("Segoe UI Semibold", 18F),
            ForeColor = Color.White,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        }, 0, 0);

        header.Controls.Add(new Label
        {
            Text = "Pick a game, click Install. Offline single-player only - never use this on anti-cheat or multiplayer games.",
            ForeColor = Color.FromArgb(150, 156, 172),
            Dock = DockStyle.Fill,
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleLeft
        }, 0, 1);

        return header;
    }

    private Control BuildFilterBar()
    {
        FlowLayoutPanel bar = new()
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.FromArgb(24, 26, 32),
            Padding = new Padding(16, 4, 16, 4)
        };

        bar.Controls.Add(new Label
        {
            Text = "Find",
            AutoSize = true,
            ForeColor = Color.FromArgb(150, 156, 172),
            Margin = new Padding(2, 6, 8, 0)
        });

        _filter.Width = 300;
        _filter.BorderStyle = BorderStyle.FixedSingle;
        _filter.BackColor = Color.FromArgb(30, 33, 41);
        _filter.ForeColor = Color.Gainsboro;
        _filter.PlaceholderText = "game name...";
        _filter.Margin = new Padding(0, 3, 0, 0);
        _filter.TextChanged += (_, _) => ApplyFilter();
        bar.Controls.Add(_filter);

        return bar;
    }

    private Control BuildGameList()
    {
        _games.Dock = DockStyle.Fill;
        _games.View = View.Details;
        _games.FullRowSelect = true;
        _games.MultiSelect = true;
        _games.HideSelection = false;
        _games.BorderStyle = BorderStyle.None;
        _games.BackColor = Color.FromArgb(30, 33, 41);
        _games.ForeColor = Color.Gainsboro;
        _games.HeaderStyle = ColumnHeaderStyle.Nonclickable;
        _games.Columns.Add("Game", 330);
        _games.Columns.Add("Status", 95);
        _games.Columns.Add("App ID", 80);
        _games.Columns.Add("Install folder", 420);
        _games.DoubleClick += (_, _) => OpenFolder();

        _empty.Dock = DockStyle.Fill;
        _empty.TextAlign = ContentAlignment.MiddleCenter;
        _empty.ForeColor = Color.FromArgb(120, 126, 142);
        _empty.Text = "Looking for Steam games...";
        _empty.Visible = false;

        Panel host = new()
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(14, 6, 14, 12),
            BackColor = Color.FromArgb(24, 26, 32)
        };
        host.Controls.Add(_games);
        host.Controls.Add(_empty);

        return host;
    }

    private Control BuildFooter()
    {
        _status.Dock = DockStyle.Fill;
        _status.TextAlign = ContentAlignment.MiddleLeft;
        _status.ForeColor = Color.FromArgb(150, 156, 172);
        _status.Padding = new Padding(20, 0, 0, 0);
        _status.AutoEllipsis = true;

        ConfigureButton(_installButton, "Install", true);
        _installButton.Click += async (_, _) => await InstallSelectedAsync();

        ConfigureButton(_uninstallButton, "Uninstall", false);
        _uninstallButton.Click += async (_, _) => await UninstallSelectedAsync();

        ConfigureButton(_folderButton, "Folder", false);
        _folderButton.Click += (_, _) => OpenFolder();

        ConfigureButton(_backupButton, "Backups", false);
        _backupButton.Click += (_, _) => OpenBackups();

        ConfigureButton(_dlcButton, "DLC files", false);
        _dlcButton.Click += (_, _) => OpenDlcHelp();

        ConfigureButton(_refreshButton, "Refresh", false);
        _refreshButton.Click += async (_, _) => await RefreshAsync();

        FlowLayoutPanel actions = new()
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            AutoSize = true,
            Padding = new Padding(0, 13, 10, 0)
        };
        actions.Controls.Add(_installButton);
        actions.Controls.Add(_uninstallButton);
        actions.Controls.Add(_backupButton);
        actions.Controls.Add(_dlcButton);
        actions.Controls.Add(_folderButton);
        actions.Controls.Add(_refreshButton);

        TableLayoutPanel footer = new()
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.FromArgb(18, 20, 26)
        };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        footer.Controls.Add(_status, 0, 0);
        footer.Controls.Add(actions, 1, 0);

        return footer;
    }

    private static void ConfigureButton(Button button, string text, bool accent)
    {
        button.Text = text;
        button.AutoSize = true;
        button.Padding = new Padding(12, 4, 12, 4);
        button.Margin = new Padding(6, 0, 0, 0);
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0;
        button.BackColor = accent ? Color.FromArgb(226, 74, 54) : Color.FromArgb(52, 56, 68);
        button.ForeColor = Color.White;
        button.Cursor = Cursors.Hand;
        button.UseVisualStyleBackColor = false;
    }

    private async Task RefreshAsync()
    {
        if (_busy)
            return;

        SetBusy(true, "Scanning Steam libraries...");

        try
        {
            _allGames = await Task.Run(SteamScanner.Scan);
        }
        catch (Exception ex)
        {
            SetBusy(false, "Scan failed: " + ex.Message);
            return;
        }

        SetBusy(false, string.Empty);
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        if (_busy)
            return;

        string query = _filter.Text.Trim();
        List<GameEntry> visible = query.Length == 0
            ? _allGames
            : _allGames.Where(game => game.Name.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList();

        HashSet<string> previous = SelectedGames().Select(game => game.AppId).ToHashSet();

        _games.BeginUpdate();
        _games.Items.Clear();
        foreach (GameEntry game in visible)
        {
            ListViewItem item = new(game.Name) { Tag = game };
            item.SubItems.Add(game.Status);
            item.SubItems.Add(game.AppId);
            item.SubItems.Add(game.InstallDir);
            item.ForeColor = game.Installed ? Color.FromArgb(126, 217, 87) : Color.Gainsboro;
            _games.Items.Add(item);
            if (previous.Contains(game.AppId))
                item.Selected = true;
        }

        _games.EndUpdate();

        _empty.Visible = visible.Count == 0;
        _empty.Text = _allGames.Count == 0
            ? "No Steam games with Steamworks found.\r\nMake sure Steam is installed and a game has been launched at least once."
            : $"No game matches \"{query}\".";

        int installed = _allGames.Count(game => game.Installed);
        _status.Text = visible.Count == _allGames.Count
            ? $"{_allGames.Count} games, {installed} installed."
            : $"{visible.Count} of {_allGames.Count} shown, {installed} installed.";
    }

    private async Task InstallSelectedAsync()
    {
        List<GameEntry> targets = SelectedGames();
        if (targets.Count == 0)
        {
            MessageBox.Show(this, "Select one or more games first.", "Creamy",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        List<string> running = await RunningGamesAsync(targets);
        if (running.Count > 0)
        {
            MessageBox.Show(this,
                "Close these games before installing:" + Environment.NewLine + Environment.NewLine +
                string.Join(Environment.NewLine, running) +
                $"{Environment.NewLine}{Environment.NewLine}Other games can stay open - only the game being modified matters.",
                "Creamy", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        DialogResult confirm = MessageBox.Show(this,
            $"Install the DLC unlocker into {targets.Count} game(s)?{Environment.NewLine}{Environment.NewLine}" +
            "Use this only on offline single-player games. Games with anti-cheat or online multiplayer can get your Steam account banned.",
            "Creamy", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
        if (confirm != DialogResult.Yes)
            return;

        await ApplyAsync(targets, Unlocker.Install, "Installed");
    }

    private async Task UninstallSelectedAsync()
    {
        List<GameEntry> targets = SelectedGames();
        if (targets.Count == 0)
        {
            MessageBox.Show(this, "Select one or more games first.", "Creamy",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        List<GameEntry> installed = targets.Where(game => game.Installed).ToList();
        if (installed.Count == 0)
        {
            MessageBox.Show(this,
                targets.Count == 1
                    ? "This game does not have the unlocker installed, so there is nothing to revert."
                    : "None of the selected games have the unlocker installed.",
                "Creamy", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        List<string> running = await RunningGamesAsync(installed);
        if (running.Count > 0)
        {
            MessageBox.Show(this,
                "Close these games before uninstalling:" + Environment.NewLine + Environment.NewLine +
                string.Join(Environment.NewLine, running) +
                $"{Environment.NewLine}{Environment.NewLine}Other games can stay open - only the game being modified matters.",
                "Creamy", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        await ApplyAsync(installed, Unlocker.Uninstall, "Reverted");
    }

    private static Task<List<string>> RunningGamesAsync(List<GameEntry> targets)
        => Task.Run(() => targets
            .Select(game => (game, detail: GameProcess.Describe(game)))
            .Where(pair => pair.detail is not null)
            .Select(pair => $"{pair.game.Name} - {pair.detail}")
            .ToList());

    private void OpenBackups()
    {
        List<GameEntry> selected = SelectedGames();
        if (selected.Count != 1)
        {
            MessageBox.Show(this, "Select exactly one game to manage its backups.", "Creamy",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using BackupForm form = new(selected[0]);
        if (form.ShowDialog(this) == DialogResult.OK)
            _ = RefreshAsync();
    }

    private void OpenDlcHelp()
    {
        List<GameEntry> selected = SelectedGames();
        if (selected.Count != 1)
        {
            MessageBox.Show(this, "Select one game to see why its DLC may not appear.", "Creamy",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using DlcHelpForm form = new(selected[0]);
        form.ShowDialog(this);
    }

    private async Task ApplyAsync(List<GameEntry> targets, Action<string, bool> action, string verb)
    {
        SetBusy(true, $"{verb}...");
        List<string> errors = [];

        await Task.Run(() =>
        {
            foreach (GameEntry game in targets)
            {
                try
                {
                    action(game.DllDir!, game.Is64);
                }
                catch (UnauthorizedAccessException)
                {
                    errors.Add($"{game.Name} - access denied, needs administrator rights");
                }
                catch (Exception ex)
                {
                    errors.Add($"{game.Name} - {ex.Message}");
                }
            }
        });

        SetBusy(false, $"{verb} {targets.Count - errors.Count}/{targets.Count} game(s).");

        if (errors.Count > 0)
        {
            string details = string.Join(Environment.NewLine, errors.Take(10));
            if (errors.Any(error => error.Contains("administrator")))
            {
                DialogResult elevate = MessageBox.Show(this,
                    details + $"{Environment.NewLine}{Environment.NewLine}Restart Creamy as administrator and try again?",
                    "Creamy", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (elevate == DialogResult.Yes)
                {
                    RestartElevated();
                    return;
                }
            }
            else
            {
                MessageBox.Show(this, details, "Creamy", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        await RefreshAsync();
    }

    private void OpenFolder()
    {
        GameEntry? game = SelectedGames().FirstOrDefault();
        if (game is null)
        {
            MessageBox.Show(this, "Select a game first.", "Creamy",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        string target = game.DllDir ?? game.InstallDir;
        if (!Directory.Exists(target))
            return;

        Process.Start(new ProcessStartInfo("explorer.exe", $"\"{target}\"") { UseShellExecute = true });
    }

    private void RestartElevated()
    {
        string? executable = Environment.ProcessPath;
        if (executable is null)
            return;

        try
        {
            Process.Start(new ProcessStartInfo(executable) { UseShellExecute = true, Verb = "runas" });
            Close();
        }
        catch
        {
            // User dismissed the UAC prompt.
        }
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.F5)
        {
            e.Handled = true;
            _ = RefreshAsync();
        }
        else if (e.Control && e.KeyCode == Keys.F)
        {
            e.Handled = true;
            _filter.Focus();
            _filter.SelectAll();
        }
    }

    private List<GameEntry> SelectedGames()
        => _games.SelectedItems.Cast<ListViewItem>().Select(item => (GameEntry)item.Tag!).ToList();

    private void SetBusy(bool busy, string message)
    {
        _busy = busy;
        _status.Text = message;
        _refreshButton.Enabled = !busy;
        _installButton.Enabled = !busy;
        _uninstallButton.Enabled = !busy;
        UseWaitCursor = busy;
    }
}
