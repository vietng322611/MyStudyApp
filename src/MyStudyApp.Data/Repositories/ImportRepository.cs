using Microsoft.Data.Sqlite;
using MyStudyApp.Data.Import;

namespace MyStudyApp.Data.Repositories;

/// <summary>Ghi kết quả import vào DB: all-or-nothing trong một transaction, tự tạo môn còn thiếu.</summary>
public sealed class ImportRepository
{
    private readonly SqliteConnection _connection;

    public ImportRepository(SqliteConnection connection)
    {
        _connection = connection;
    }

    /// <summary>
    /// Ghi toàn bộ dòng hợp lệ. Nếu bất kỳ dòng nào lỗi thì không ghi gì.
    /// Returns: số câu đã thêm, số môn đã tạo.
    /// </summary>
    public (int QuestionsAdded, int SubjectsCreated) Import(ImportPreview preview)
    {
        ArgumentNullException.ThrowIfNull(preview);

        if (!preview.CanImport)
        {
            throw new InvalidOperationException("Cannot import a file that contains errors.");
        }

        using var transaction = _connection.BeginTransaction();
        try
        {
            var subjectIds = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var questionsAdded = 0;
            var subjectsCreated = 0;
            var now = DateTime.UtcNow.ToString("O");

            foreach (var row in preview.Rows)
            {
                var subjectName = row.SubjectName!.Trim();
                if (!subjectIds.TryGetValue(subjectName, out var subjectId))
                {
                    subjectId = FindSubjectByName(subjectName, transaction);
                    if (subjectId == 0)
                    {
                        subjectId = InsertSubject(subjectName, now, transaction);
                        subjectsCreated++;
                    }

                    subjectIds[subjectName] = subjectId;
                }

                var questionId = InsertQuestion(subjectId, row, now, transaction);
                InsertOptions(questionId, row, transaction);
                questionsAdded++;
            }

            transaction.Commit();
            return (questionsAdded, subjectsCreated);
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    private int FindSubjectByName(string name, SqliteTransaction transaction)
    {
        using var command = _connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT SubjectId FROM Subject WHERE Name = @name COLLATE NOCASE LIMIT 1;";
        command.Parameters.AddWithValue("@name", name);
        var result = command.ExecuteScalar();
        return result is null or DBNull ? 0 : Convert.ToInt32(result);
    }

    private int InsertSubject(string name, string now, SqliteTransaction transaction)
    {
        using var command = _connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "INSERT INTO Subject (Name, CreatedAt, UpdatedAt) VALUES (@name, @now, @now); SELECT last_insert_rowid();";
        command.Parameters.AddWithValue("@name", name);
        command.Parameters.AddWithValue("@now", now);
        return Convert.ToInt32(command.ExecuteScalar()!);
    }

    private int InsertQuestion(int subjectId, ImportRowResult row, string now, SqliteTransaction transaction)
    {
        using var command = _connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = @"
            INSERT INTO Question (SubjectId, Content, Explanation, CreatedAt, UpdatedAt)
            VALUES (@subjectId, @content, @explanation, @now, @now);
            SELECT last_insert_rowid();";
        command.Parameters.AddWithValue("@subjectId", subjectId);
        command.Parameters.AddWithValue("@content", row.Content!);
        command.Parameters.AddWithValue("@explanation", (object?)row.Explanation ?? DBNull.Value);
        command.Parameters.AddWithValue("@now", now);
        return Convert.ToInt32(command.ExecuteScalar()!);
    }

    private void InsertOptions(int questionId, ImportRowResult row, SqliteTransaction transaction)
    {
        var options = new[] { row.OptionA, row.OptionB, row.OptionC, row.OptionD };
        using var command = _connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "INSERT INTO AnswerOption (QuestionId, Content, IsCorrect, DisplayOrder) VALUES (@questionId, @content, @isCorrect, @displayOrder);";
        for (var i = 0; i < options.Length; i++)
        {
            command.Parameters.Clear();
            command.Parameters.AddWithValue("@questionId", questionId);
            command.Parameters.AddWithValue("@content", options[i] ?? string.Empty);
            command.Parameters.AddWithValue("@isCorrect", i == row.CorrectIndex ? 1 : 0);
            command.Parameters.AddWithValue("@displayOrder", i + 1);
            command.ExecuteNonQuery();
        }
    }
}
