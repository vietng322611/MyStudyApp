using Microsoft.Data.Sqlite;
using MyStudyApp.Core.Models;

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
        command.Parameters.AddWithValue("@name", name.Trim());
        command.Parameters.AddWithValue("@now", DateTime.UtcNow.ToString("O"));
        command.ExecuteNonQuery();
        using var idCommand = _connection.CreateCommand();
        idCommand.CommandText = "SELECT last_insert_rowid();";
        return Convert.ToInt32(idCommand.ExecuteScalar()!);
    }

    public void Rename(int subjectId, string name)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = "UPDATE Subject SET Name = @name, UpdatedAt = @now WHERE SubjectId = @subjectId;";
        command.Parameters.AddWithValue("@subjectId", subjectId);
        command.Parameters.AddWithValue("@name", name.Trim());
        command.Parameters.AddWithValue("@now", DateTime.UtcNow.ToString("O"));
        command.ExecuteNonQuery();
    }

    /// <summary>Xóa môn cùng toàn bộ câu, lựa chọn và tiến độ của môn trong một transaction.</summary>
    public void Delete(int subjectId)
    {
        using var transaction = _connection.BeginTransaction();
        try
        {
            using (var command = _connection.CreateCommand())
            {
                command.Transaction = transaction;
                command.CommandText = @"
                    DELETE FROM QuestionProgress
                    WHERE QuestionId IN (SELECT QuestionId FROM Question WHERE SubjectId = @subjectId);";
                command.Parameters.AddWithValue("@subjectId", subjectId);
                command.ExecuteNonQuery();
            }

            using (var command = _connection.CreateCommand())
            {
                command.Transaction = transaction;
                command.CommandText = "DELETE FROM AnswerOption WHERE QuestionId IN (SELECT QuestionId FROM Question WHERE SubjectId = @subjectId);";
                command.Parameters.AddWithValue("@subjectId", subjectId);
                command.ExecuteNonQuery();
            }

            using (var command = _connection.CreateCommand())
            {
                command.Transaction = transaction;
                command.CommandText = "DELETE FROM Question WHERE SubjectId = @subjectId;";
                command.Parameters.AddWithValue("@subjectId", subjectId);
                command.ExecuteNonQuery();
            }

            using (var command = _connection.CreateCommand())
            {
                command.Transaction = transaction;
                command.CommandText = "DELETE FROM Subject WHERE SubjectId = @subjectId;";
                command.Parameters.AddWithValue("@subjectId", subjectId);
                command.ExecuteNonQuery();
            }

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    /// <summary>Xoá nhiều môn trong một transaction — cùng ngữ nghĩa với <see cref="Delete"/>.</summary>
    public void DeleteMany(IReadOnlyCollection<int> subjectIds)
    {
        ArgumentNullException.ThrowIfNull(subjectIds);
        if (subjectIds.Count == 0)
        {
            return;
        }

        using var transaction = _connection.BeginTransaction();
        try
        {
            foreach (var subjectId in subjectIds)
            {
                foreach (var sql in new[]
                {
                    "DELETE FROM QuestionProgress WHERE QuestionId IN (SELECT QuestionId FROM Question WHERE SubjectId = @id);",
                    "DELETE FROM AnswerOption WHERE QuestionId IN (SELECT QuestionId FROM Question WHERE SubjectId = @id);",
                    "DELETE FROM Question WHERE SubjectId = @id;",
                    "DELETE FROM Subject WHERE SubjectId = @id;"
                })
                {
                    using var command = _connection.CreateCommand();
                    command.Transaction = transaction;
                    command.CommandText = sql;
                    command.Parameters.AddWithValue("@id", subjectId);
                    command.ExecuteNonQuery();
                }
            }

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public List<Subject> List()
    {
        using var command = _connection.CreateCommand();
        command.CommandText = "SELECT SubjectId, Name, CreatedAt, UpdatedAt FROM Subject ORDER BY Name COLLATE NOCASE;";
        var result = new List<Subject>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            result.Add(new Subject
            {
                SubjectId = reader.GetInt32(0),
                Name = reader.GetString(1),
                CreatedAt = DateTime.TryParse(reader.GetString(2), out var created) ? created : default,
                UpdatedAt = DateTime.TryParse(reader.GetString(3), out var updated) ? updated : default
            });
        }

        return result;
    }

    public Subject? Get(int subjectId) => List().FirstOrDefault(s => s.SubjectId == subjectId);
}
