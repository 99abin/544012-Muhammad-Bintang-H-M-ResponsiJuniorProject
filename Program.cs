namespace DeveloperPerformanceTracker;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }

    internal static string ReadConnectionString()
    {
        var value = Environment.GetEnvironmentVariable("TRACKER_CONNECTION_STRING");
        var path = Path.Combine(AppContext.BaseDirectory, "connection.txt");
        if (string.IsNullOrWhiteSpace(value) && File.Exists(path)) value = File.ReadAllText(path).Trim();
        if (string.IsNullOrWhiteSpace(value))
            throw new InvalidOperationException(
                "Database connection is not configured. Set TRACKER_CONNECTION_STRING or place connection.txt beside the executable, then click Reload.");
        return value;
    }
}
