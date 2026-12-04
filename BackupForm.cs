namespace Creamy;

internal sealed class BackupForm : Form
{
    private readonly GameEntry _game;
    private readonly ListView _list = new();
    private readonly Button _createButton = new();
    private readonly Button _restoreButton = new();
    private readonly Button _deleteButton = new();
    private readonly Label _status = new();

    public BackupForm(GameEntry game)
    {
        _game = game;

        Text = $"Backups - {game.Name}";
        AutoScaleMode = AutoScaleMode.Dpi;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.SizableToolWindow;
        MinimizeBox = false;
        ShowInTaskbar = false;
        Font = new Font("Segoe UI", 9F);
        BackColor = Color.FromArgb(24, 26, 32);
        ForeColor = Color.Gainsboro;
        ClientSize = new Size(660, 420);
        MinimumSize = new Size(560, 340);

        BuildUi();
        LoadBackups();
    }

    private void BuildUi()
    {
        TableLayoutPanel root = new()
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Color.FromArgb(24, 26, 32),
            Padding = new Padding(14)
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 52F));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 52F));

        root.Controls.Add(new Label
        {
            Dock = DockStyle.Fill,
            AutoSize = false,
            ForeColor = Color.FromArgb(150, 156, 172),
            Text = "Copies of the game's original Steamworks DLL. Restoring one puts the original back " +
                   "and removes the unlocker.",
            TextAlign = ContentAlignment.MiddleLeft
        }, 0, 0);

        _list.Dock = DockStyle.Fill;
        _list.View = View.Details;
        _list.FullRowSelect = true;
        _list.MultiSelect = false;
        _list.HideSelection = false;
        _list.BorderStyle = BorderStyle.None;
        _list.BackColor = Color.FromArgb(30, 33, 41);
        _list.ForeColor = Color.Gainsboro;
        _list.HeaderStyle = ColumnHeaderStyle.Nonclickable;
        _list.Columns.Add("Created", 160);
        _list.Columns.Add("Size", 90);
        _list.Columns.Add("File", 360);
        _list.DoubleClick += (_, _) => RestoreSelected();
        root.Controls.Add(_list, 0, 1);

        _createButton.Text = "Create backup";
        _createButton.AutoSize = true;
        _createButton.Padding = new Padding(10, 4, 10, 4);
        _createButton.FlatStyle = FlatStyle.Flat;
        _createButton.FlatAppearance.BorderSize = 0;
        _createButton.BackColor = Color.FromArgb(226, 74, 54);
        _createButton.ForeColor = Color.White;
        _createButton.UseVisualStyleBackColor = false;
        _createButton.Cursor = Cursors.Hand;
        _createButton.Click += (_, _) => CreateBackup();

        _restoreButton.Text = "Restore selected";
        _restoreButton.AutoSize = true;
        _restoreButton.Padding = new Padding(10, 4, 10, 4);
        _restoreButton.FlatStyle = FlatStyle.Flat;
        _restoreButton.FlatAppearance.BorderSize = 0;
        _restoreButton.BackColor = Color.FromArgb(52, 56, 68);
        _restoreButton.ForeColor = Color.White;
        _restoreButton.UseVisualStyleBackColor = false;
        _restoreButton.Cursor = Cursors.Hand;
        _restoreButton.Click += (_, _) => RestoreSelected();

        _deleteButton.Text = "Delete";
        _deleteButton.AutoSize = true;
        _deleteButton.Padding = new Padding(10, 4, 10, 4);
        _deleteButton.FlatStyle = FlatStyle.Flat;
        _deleteButton.FlatAppearance.BorderSize = 0;
        _deleteButton.BackColor = Color.FromArgb(52, 56, 68);
        _deleteButton.ForeColor = Color.White;
        _deleteButton.UseVisualStyleBackColor = false;
        _deleteButton.Cursor = Cursors.Hand;
        _deleteButton.Click += (_, _) => DeleteSelected();

        Button closeButton = new()
        {
            Text = "Close",
            AutoSize = true,
            Padding = new Padding(10, 4, 10, 4),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(52, 56, 68),
            ForeColor = Color.White,
            UseVisualStyleBackColor = false,
            Cursor = Cursors.Hand
        };
        closeButton.FlatAppearance.BorderSize = 0;
        closeButton.Click += (_, _) => Close();

        FlowLayoutPanel actions = new()
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            AutoSize = true
        };
        actions.Controls.Add(closeButton);
        actions.Controls.Add(_deleteButton);
        actions.Controls.Add(_restoreButton);
        actions.Controls.Add(_createButton);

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

        _status.Dock = DockStyle.Fill;
        _status.TextAlign = ContentAlignment.MiddleLeft;
        _status.ForeColor = Color.FromArgb(150, 156, 172);
        _status.AutoEllipsis = true;

        root.Controls.Add(footer, 0, 2);
        Controls.Add(root);
    }

    private void LoadBackups()
    {
        IReadOnlyList<BackupInfo> backups = BackupStore.List(_game);

        _list.BeginUpdate();
        _list.Items.Clear();
        foreach (BackupInfo backup in backups)
        {
            ListViewItem item = new(backup.Created.ToString("yyyy-MM-dd HH:mm")) { Tag = backup };
            item.SubItems.Add(backup.SizeText);
            item.SubItems.Add(backup.Name);
            _list.Items.Add(item);
        }

        _list.EndUpdate();

        if (_list.Items.Count > 0)
            _list.Items[0].Selected = true;

        _status.Text = backups.Count == 0
            ? "No backups yet."
            : $"{backups.Count} backup(s).";
        _restoreButton.Enabled = backups.Count > 0;
        _deleteButton.Enabled = backups.Count > 0;
    }

    private void CreateBackup()
    {
        try
        {
            BackupInfo backup = BackupStore.Create(_game);
            LoadBackups();
            _status.Text = $"Backup created: {backup.Name}";
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Creamy", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void RestoreSelected()
    {
        if (_list.SelectedItems.Count == 0 || _list.SelectedItems[0].Tag is not BackupInfo backup)
        {
            MessageBox.Show(this, "Select a backup first.", "Creamy",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        string? running = GameProcess.Describe(_game);
        if (running is not null)
        {
            MessageBox.Show(this,
                $"{_game.Name} is running ({running}).{Environment.NewLine}{Environment.NewLine}" +
                "Close it and try again. Other games can stay open.",
                "Creamy", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        DialogResult confirm = MessageBox.Show(this,
            $"Restore the original DLL from {backup.Created:yyyy-MM-dd HH:mm}?{Environment.NewLine}{Environment.NewLine}" +
            "This removes the unlocker and puts your original Steamworks DLL back.",
            "Creamy", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (confirm != DialogResult.Yes)
            return;

        try
        {
            BackupStore.Restore(_game, backup);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (UnauthorizedAccessException)
        {
            MessageBox.Show(this,
                "Access denied. Close Creamy and run it as administrator, then try again.",
                "Creamy", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Creamy", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void DeleteSelected()
    {
        if (_list.SelectedItems.Count == 0 || _list.SelectedItems[0].Tag is not BackupInfo backup)
            return;

        DialogResult confirm = MessageBox.Show(this, $"Delete {backup.Name}?", "Creamy",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (confirm != DialogResult.Yes)
            return;

        try
        {
            BackupStore.Delete(backup);
            LoadBackups();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Creamy", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
