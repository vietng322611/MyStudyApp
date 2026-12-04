using Microsoft.Data.Sqlite;

namespace MyStudyApp.Data.Repositories;

public sealed class SubjectRepository
{
    private readonly SqliteConnection _connection;

    public SubjectRepository(SqliteConnection connection)
    {
        _connection = connection;
    }

    public int Add(string name)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = "INSERT INTO Subject (Name, CreatedAt, UpdatedAt) VALUES (@name, @now, @now);";
        command.Parameters.AddWithValue("@name", name);
        command.Parameters.AddWithValue("@now", DateTime.UtcNow.ToString("O"));
        command.ExecuteNonQuery();
        using var idCommand = _connection.CreateCommand();
        idCommand.CommandText = "SELECT last_insert_rowid();";
        return Convert.ToInt32(idCommand.ExecuteScalar()!);
    }
}
