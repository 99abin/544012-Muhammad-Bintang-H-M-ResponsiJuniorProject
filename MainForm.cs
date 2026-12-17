namespace DeveloperPerformanceTracker;

public sealed class MainForm : Form
{
    private TrackerDatabase? database;
    private readonly TextBox name = new() { MaxLength = 120, Dock = DockStyle.Top, AccessibleName = "Developer name" };
    private readonly ComboBox project = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Top, AccessibleName = "Assigned project" };
    private readonly ComboBox contract = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Top, AccessibleName = "Contract status" };
    private readonly NumericUpDown features = new() { Maximum = 1000000, Dock = DockStyle.Top, AccessibleName = "Completed features", ThousandsSeparator = true };
    private readonly NumericUpDown bugs = new() { Maximum = 1000000, Dock = DockStyle.Top, AccessibleName = "Bug count", ThousandsSeparator = true };
    private readonly Label score = Ui.Label("Score: 0");
    private readonly Label mode = Ui.Label("New developer");
    private readonly Label status = Ui.Label("Connecting to PostgreSQL...");
    private readonly DataGridView grid = Ui.Grid();
    private readonly TableLayoutPanel body;
    private readonly Button reload;
    private readonly Button save;
    private readonly Button delete;
    private bool busy;
    private bool ready;
    private int? selectedId;

    public MainForm()
    {
        Text = "Developer Performance Tracker";
        Font = new Font("Segoe UI", 10);
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        MinimumSize = new Size(1120, 740);
        Size = new Size(1250, 820);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = SystemColors.Window;
        ForeColor = SystemColors.WindowText;

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(20), ColumnCount = 1, RowCount = 4 };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
        var title = Ui.Label("Developer performance");
        title.Font = new Font(Font.FontFamily, 19, FontStyle.Bold);
        title.ForeColor = SystemInformation.HighContrast ? SystemColors.WindowText : Color.FromArgb(0, 88, 82);
        root.Controls.Add(title, 0, 0);
        var toolbar = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Top, WrapContents = false };
        reload = Ui.Button("&Reload", async (_, _) => await RunAsync(ReloadAsync));
        toolbar.Controls.Add(reload);
        toolbar.Controls.Add(Ui.Label("Select a row to edit. Scores update from completed features and bugs."));
        root.Controls.Add(toolbar, 0, 1);

        body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Enabled = false };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 330));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        var editor = new TableLayoutPanel { ColumnCount = 1, Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(0, 0, 20, 0) };
        mode.Font = new Font(Font, FontStyle.Bold);
        editor.Controls.Add(mode);
        AddField(editor, "Developer &name", name);
        AddField(editor, "&Project", project);
        editor.Controls.Add(Ui.Button("Manage pro&jects", async (_, _) => await RunAsync(async () =>
        {
            UseWaitCursor = false;
            status.Text = "Managing projects...";
            using var dialog = new ProjectsForm(database!);
            dialog.ShowDialog(this);
            UseWaitCursor = true;
            await RefreshDataAsync();
        })));
        AddField(editor, "&Contract status", contract);
        contract.Items.AddRange([Performance.FullTime, Performance.Freelance]);
        contract.SelectedIndex = 0;
        AddField(editor, "Completed &features", features);
        AddField(editor, "&Bugs found", bugs);
        editor.Controls.Add(score);
        editor.Controls.Add(new Label { AutoSize = true, MaximumSize = new Size(285, 0),
            Text = "Full time: 10 × features − 5 × bugs\nFreelance: 100 × (1 − 2 × bugs / (3 × features))\nFreelance with no features: 0.\nScores are rounded; negative scores are allowed.", Margin = new Padding(0, 4, 0, 12) });
        var actions = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
        save = Ui.Button("&Save developer", async (_, _) => await RunAsync(SaveAsync));
        delete = Ui.Button("&Delete", async (_, _) => await RunAsync(DeleteAsync));
        actions.Controls.Add(save);
        actions.Controls.Add(Ui.Button("&New / clear", (_, _) => ClearEditor()));
        actions.Controls.Add(delete);
        editor.Controls.Add(actions);
        body.Controls.Add(editor, 0, 0);

        foreach (var (property, heading, weight) in new[] {
            ("Id", "ID", 35f), ("Name", "Developer", 130f), ("ProjectName", "Project", 130f),
            ("Contract", "Contract", 85f), ("Features", "Features", 65f), ("Bugs", "Bugs", 50f), ("Score", "Score", 60f) })
            grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = property, HeaderText = heading,
                FillWeight = weight, MinimumWidth = property == "Id" ? 40 : 65, SortMode = DataGridViewColumnSortMode.NotSortable });
        grid.SelectionChanged += (_, _) => SelectDeveloper();
        body.Controls.Add(grid, 1, 0);
        root.Controls.Add(body, 0, 2);
        status.AutoSize = false;
        status.Dock = DockStyle.Fill;
        status.AccessibleName = "Database status";
        status.AccessibleRole = AccessibleRole.StatusBar;
        root.Controls.Add(status, 0, 3);
        Controls.Add(root);

        contract.SelectedIndexChanged += (_, _) => UpdateScore();
        features.ValueChanged += (_, _) => UpdateScore();
        bugs.ValueChanged += (_, _) => UpdateScore();
        Shown += async (_, _) => await RunAsync(ReloadAsync);
        FormClosing += (_, e) => { if (busy) e.Cancel = true; };
        FormClosed += (_, _) => database?.Dispose();
        UpdateActions();
    }

    private static void AddField(TableLayoutPanel editor, string label, Control field)
    {
        editor.Controls.Add(Ui.Label(label));
        field.Margin = new Padding(0, 0, 0, 4);
        editor.Controls.Add(field);
    }

    private async Task ReloadAsync()
    {
        ready = false;
        database?.Dispose();
        database = null;
        database = new TrackerDatabase(Program.ReadConnectionString());
        await database.InitializeAsync();
        await RefreshDataAsync();
        ready = true;
    }

    private async Task RefreshDataAsync()
    {
        var projects = await database!.GetProjectsAsync();
        var developers = await database.GetDevelopersAsync();
        var previousProject = (project.SelectedItem as Project)?.Id;
        project.DataSource = projects;
        project.DisplayMember = nameof(Project.Name);
        project.ValueMember = nameof(Project.Id);
        if (previousProject.HasValue) project.SelectedValue = previousProject.Value;
        grid.DataSource = developers;
        ClearEditor();
        status.Text = projects.Count == 0 ? "No projects yet. Choose Manage projects to add your first project."
            : developers.Count == 0 ? "No developers yet. Enter a name, choose a project, and save."
            : $"{developers.Count} developer record(s). Select a row to edit or choose New / clear.";
    }

    private async Task SaveAsync()
    {
        if (project.SelectedItem is not Project assigned) throw new ArgumentException("Add or choose a project first.");
        selectedId = await database!.SaveDeveloperAsync(selectedId, name.Text, assigned.Id,
            contract.Text, (int)features.Value, (int)bugs.Value);
        mode.Text = $"Editing developer #{selectedId}";
        await RefreshDataAsync();
        status.Text = "Developer saved. " + status.Text;
    }

    private async Task DeleteAsync()
    {
        if (selectedId is not int id) return;
        if (MessageBox.Show(this, $"Delete developer '{name.Text}'? This cannot be undone.",
            "Delete developer", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2) != DialogResult.Yes)
        {
            status.Text = "Deletion cancelled.";
            return;
        }
        await database!.DeleteDeveloperAsync(id);
        ClearEditor();
        await RefreshDataAsync();
        status.Text = "Developer deleted. " + status.Text;
    }

    private void SelectDeveloper()
    {
        if (grid.SelectedRows.Count == 0 || grid.SelectedRows[0].DataBoundItem is not Developer developer) return;
        selectedId = developer.Id;
        name.Text = developer.Name;
        project.SelectedValue = developer.ProjectId;
        contract.SelectedItem = developer.Contract;
        features.Value = developer.Features;
        bugs.Value = developer.Bugs;
        mode.Text = $"Editing developer #{developer.Id}";
        UpdateActions();
    }

    private void ClearEditor()
    {
        grid.ClearSelection();
        selectedId = null;
        name.Clear();
        contract.SelectedIndex = 0;
        features.Value = bugs.Value = 0;
        mode.Text = "New developer";
        UpdateActions();
    }

    private void UpdateScore() => score.Text = $"Score: {Performance.Calculate(contract.Text, (int)features.Value, (int)bugs.Value)}";

    private void UpdateActions()
    {
        save.Enabled = project.Items.Count > 0;
        delete.Enabled = selectedId.HasValue;
    }

    private async Task RunAsync(Func<Task> action)
    {
        if (busy) return;
        busy = true;
        body.Enabled = reload.Enabled = false;
        UseWaitCursor = true;
        status.Text = "Working...";
        try { await action(); }
        catch (Exception error)
        {
            status.Text = Ui.ErrorMessage(error);
            MessageBox.Show(this, status.Text, "Tracker", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            busy = false;
            body.Enabled = ready;
            reload.Enabled = true;
            UseWaitCursor = false;
            UpdateActions();
        }
    }
}
