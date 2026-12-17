namespace DeveloperPerformanceTracker;

internal sealed class ProjectsForm : Form
{
    private readonly TrackerDatabase database;
    private readonly ListBox list = new() { Dock = DockStyle.Fill, DisplayMember = nameof(Project.Name), AccessibleName = "Projects" };
    private readonly TextBox name = new() { Dock = DockStyle.Top, MaxLength = 120, AccessibleName = "Project name" };
    private readonly Label status = Ui.Label("Loading projects...");
    private readonly Label mode = Ui.Label("New project");
    private readonly FlowLayoutPanel actions = new() { AutoSize = true, Dock = DockStyle.Top };
    private readonly Button delete;
    private readonly Button reload;
    private readonly Button close;
    private bool busy;
    private bool loaded;
    private int? selectedId;

    public ProjectsForm(TrackerDatabase database)
    {
        this.database = database;
        Text = "Projects";
        Font = new Font("Segoe UI", 10);
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = SystemColors.Window;
        ForeColor = SystemColors.WindowText;
        MinimumSize = new Size(560, 600);
        Size = new Size(620, 660);
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(20), ColumnCount = 1, RowCount = 7 };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        for (var i = 0; i < 4; i++) root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        root.Controls.Add(Ui.Label("Projects must have no assigned developers before they can be deleted."), 0, 0);
        root.Controls.Add(list, 0, 1);
        mode.Font = new Font(Font, FontStyle.Bold);
        root.Controls.Add(mode, 0, 2);
        root.Controls.Add(Ui.Label("Project &name"), 0, 3);
        root.Controls.Add(name, 0, 4);
        actions.Controls.Add(Ui.Button("&Save project", async (_, _) => await RunAsync(async () =>
        {
            selectedId = await database.SaveProjectAsync(selectedId, name.Text);
            mode.Text = $"Editing project #{selectedId}";
            await RefreshAsync();
            status.Text = "Project saved. " + status.Text;
        })));
        actions.Controls.Add(Ui.Button("&New / clear", (_, _) => ClearEditor()));
        delete = Ui.Button("&Delete", async (_, _) => await RunAsync(async () =>
        {
            if (selectedId is not int id) return;
            if (MessageBox.Show(this, $"Delete project '{name.Text}'? This cannot be undone.",
                "Delete project", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            {
                status.Text = "Deletion cancelled.";
                return;
            }
            await database.DeleteProjectAsync(id);
            ClearEditor();
            await RefreshAsync();
            status.Text = "Project deleted. " + status.Text;
        }));
        actions.Controls.Add(delete);
        reload = Ui.Button("&Reload", async (_, _) => await RunAsync(RefreshAsync));
        actions.Controls.Add(reload);
        close = Ui.Button("&Close", (_, _) => Close());
        close.DialogResult = DialogResult.Cancel;
        actions.Controls.Add(close);
        root.Controls.Add(actions, 0, 5);
        status.AutoSize = false;
        status.Dock = DockStyle.Fill;
        status.AccessibleName = "Project status";
        status.AccessibleRole = AccessibleRole.StatusBar;
        root.Controls.Add(status, 0, 6);
        Controls.Add(root);
        CancelButton = close;
        list.SelectedIndexChanged += (_, _) =>
        {
            if (list.SelectedItem is not Project project) return;
            selectedId = project.Id;
            name.Text = project.Name;
            mode.Text = $"Editing project #{project.Id}";
            delete.Enabled = true;
        };
        Shown += async (_, _) => await RunAsync(RefreshAsync);
        FormClosing += (_, e) => { if (busy) e.Cancel = true; };
    }

    private async Task RefreshAsync()
    {
        var projects = await database.GetProjectsAsync();
        list.DataSource = projects;
        loaded = true;
        ClearEditor();
        status.Text = projects.Count == 0 ? "No projects yet. Enter a project name and save."
            : $"{projects.Count} project(s). Select one to rename or delete.";
    }

    private void ClearEditor()
    {
        list.ClearSelected();
        selectedId = null;
        name.Clear();
        mode.Text = "New project";
        delete.Enabled = false;
    }

    private async Task RunAsync(Func<Task> action)
    {
        if (busy) return;
        busy = true;
        actions.Enabled = list.Enabled = name.Enabled = false;
        UseWaitCursor = true;
        status.Text = "Working...";
        try { await action(); }
        catch (Exception error)
        {
            status.Text = Ui.ErrorMessage(error);
            MessageBox.Show(this, status.Text, "Projects", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            busy = false;
            actions.Enabled = true;
            list.Enabled = name.Enabled = loaded;
            foreach (Control button in actions.Controls) button.Enabled = loaded;
            reload.Enabled = close.Enabled = true;
            delete.Enabled = loaded && selectedId.HasValue;
            UseWaitCursor = false;
        }
    }
}
