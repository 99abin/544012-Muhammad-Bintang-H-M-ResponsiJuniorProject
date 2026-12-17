using Npgsql;

namespace DeveloperPerformanceTracker;

internal static class Ui
{
    public static Button Button(string text, EventHandler click)
    {
        var button = new Button { Text = text, AutoSize = true, MinimumSize = new Size(104, 44),
            UseVisualStyleBackColor = true, Margin = new Padding(0, 0, 8, 8) };
        button.Click += click;
        return button;
    }

    public static Label Label(string text) => new()
    {
        Text = text, AutoSize = true, Dock = DockStyle.Top, Margin = new Padding(0, 8, 0, 4)
    };

    public static DataGridView Grid() => new()
    {
        Dock = DockStyle.Fill, ReadOnly = true, AutoGenerateColumns = false,
        AllowUserToAddRows = false, AllowUserToDeleteRows = false,
        AllowUserToResizeRows = false, MultiSelect = false,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        BackgroundColor = SystemColors.Window, BorderStyle = BorderStyle.FixedSingle,
        RowTemplate = { Height = 32 }, AccessibleName = "Developer records"
    };

    public static string ErrorMessage(Exception error) => error switch
    {
        PostgresException { SqlState: "23503" } =>
            "A related record is still in use or was removed. Reassign developers before deleting a project, or reload to see current projects.",
        PostgresException { SqlState: "42501" } =>
            "The database account needs permission to create tables and read or change tracker records.",
        PostgresException => "PostgreSQL could not complete the operation. Check the database setup and reload.",
        NpgsqlException or TimeoutException =>
            "Could not reach PostgreSQL. Check that it is running and that your connection settings are correct, then reload.",
        ArgumentException => error.Message,
        InvalidOperationException => error.Message,
        _ => "The operation could not be completed. Check your database configuration and reload."
    };
}
