using Microsoft.Data.Sqlite;

namespace MyStudyApp.Data.Database;

public sealed class DatabaseManager : IDisposable
{
    private readonly SqliteConnection _connection;

    private DatabaseManager(SqliteConnection connection)
    {
        _connection = connection;
    }

    public static string GetDatabasePath()
    {
        var baseDirectory = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(baseDirectory, "MyStudyApp", "study.db");
    }

    public static DatabaseManager OpenDatabase()
        => OpenDatabase(GetDatabasePath());

    public static DatabaseManager OpenDatabase(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var connection = new SqliteConnection($"Data Source={path}");
        connection.Open();
        var manager = new DatabaseManager(connection);
        manager.ApplyMigrations();
        return manager;
    }

    public SqliteConnection Connection => _connection;

    public void ApplyMigrations()
    {
        using var command = _connection.CreateCommand();
        command.CommandText = Schema.Sql;
        command.ExecuteNonQuery();

        using var versionCommand = _connection.CreateCommand();
        versionCommand.CommandText = "PRAGMA user_version = 1;";
        versionCommand.ExecuteNonQuery();
    }

    public void Dispose()
    {
        _connection.Dispose();
    }
}
