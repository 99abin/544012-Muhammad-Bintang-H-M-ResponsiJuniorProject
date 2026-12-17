using Npgsql;

namespace DeveloperPerformanceTracker;

public sealed class TrackerDatabase : IDisposable
{
    private readonly NpgsqlDataSource source;

    public TrackerDatabase(string connectionString) => source = NpgsqlDataSource.Create(connectionString);

    public async Task InitializeAsync()
    {
        using var stream = typeof(TrackerDatabase).Assembly.GetManifestResourceStream(
            "DeveloperPerformanceTracker.Database.schema.sql")
            ?? throw new InvalidOperationException("Database schema is missing.");
        using var reader = new StreamReader(stream);
        await using var command = source.CreateCommand(await reader.ReadToEndAsync());
        await command.ExecuteNonQueryAsync();
    }

    public async Task<List<Project>> GetProjectsAsync()
    {
        await using var command = source.CreateCommand(
            "SELECT id_proyek, nama_proyek FROM proyek ORDER BY nama_proyek, id_proyek");
        await using var reader = await command.ExecuteReaderAsync();
        var projects = new List<Project>();
        while (await reader.ReadAsync())
            projects.Add(new Project(reader.GetInt32(0), reader.GetString(1)));
        return projects;
    }

    public async Task<List<Developer>> GetDevelopersAsync()
    {
        await using var command = source.CreateCommand("""
            SELECT d.id_developer, d.nama_developer, d.id_proyek, p.nama_proyek,
                   d.status_kontrak, d.fitur_selesai, d.jumlah_bug
            FROM developer d JOIN proyek p ON p.id_proyek = d.id_proyek
            ORDER BY d.id_developer
            """);
        await using var reader = await command.ExecuteReaderAsync();
        var developers = new List<Developer>();
        while (await reader.ReadAsync())
            developers.Add(new Developer(reader.GetInt32(0), reader.GetString(1),
                reader.GetInt32(2), reader.GetString(3), reader.GetString(4),
                reader.GetInt32(5), reader.GetInt32(6)));
        return developers;
    }

    public async Task<int> SaveProjectAsync(int? id, string name)
    {
        name = Performance.ValidateName(name);
        await using var command = source.CreateCommand(id.HasValue
            ? "UPDATE proyek SET nama_proyek = @name WHERE id_proyek = @id RETURNING id_proyek"
            : "INSERT INTO proyek(nama_proyek) VALUES (@name) RETURNING id_proyek");
        command.Parameters.AddWithValue("name", name);
        if (id.HasValue) command.Parameters.AddWithValue("id", id.Value);
        return (int)(await command.ExecuteScalarAsync()
            ?? throw new InvalidOperationException("This project was removed. Reload the list."));
    }

    public async Task DeleteProjectAsync(int id)
    {
        await using var command = source.CreateCommand("DELETE FROM proyek WHERE id_proyek = @id");
        command.Parameters.AddWithValue("id", id);
        if (await command.ExecuteNonQueryAsync() != 1)
            throw new InvalidOperationException("This project was already removed. Reload the list.");
    }

    public async Task<int> SaveDeveloperAsync(int? id, string name, int projectId,
        string contract, int features, int bugs)
    {
        name = Performance.ValidateName(name);
        _ = Performance.Calculate(contract, features, bugs);
        if (projectId <= 0) throw new ArgumentException("Choose a project.");
        await using var command = source.CreateCommand(id.HasValue ? """
            UPDATE developer SET nama_developer = @name, id_proyek = @project,
                status_kontrak = @contract, fitur_selesai = @features, jumlah_bug = @bugs
            WHERE id_developer = @id RETURNING id_developer
            """ : """
            INSERT INTO developer(nama_developer, id_proyek, status_kontrak, fitur_selesai, jumlah_bug)
            VALUES (@name, @project, @contract, @features, @bugs) RETURNING id_developer
            """);
        command.Parameters.AddWithValue("name", name);
        command.Parameters.AddWithValue("project", projectId);
        command.Parameters.AddWithValue("contract", contract);
        command.Parameters.AddWithValue("features", features);
        command.Parameters.AddWithValue("bugs", bugs);
        if (id.HasValue) command.Parameters.AddWithValue("id", id.Value);
        return (int)(await command.ExecuteScalarAsync()
            ?? throw new InvalidOperationException("This developer was removed. Reload the list."));
    }

    public async Task DeleteDeveloperAsync(int id)
    {
        await using var command = source.CreateCommand("DELETE FROM developer WHERE id_developer = @id");
        command.Parameters.AddWithValue("id", id);
        if (await command.ExecuteNonQueryAsync() != 1)
            throw new InvalidOperationException("This developer was already removed. Reload the list.");
    }

    public void Dispose() => source.Dispose();
}
