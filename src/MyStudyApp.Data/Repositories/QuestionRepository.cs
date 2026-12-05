using Microsoft.Data.Sqlite;

namespace MyStudyApp.Data.Repositories;

public sealed class QuestionRepository
{
    private readonly SqliteConnection _connection;

    public QuestionRepository(SqliteConnection connection)
    {
        _connection = connection;
    }

    public int Add(int subjectId, string content, string? explanation, int correctOptionIndex, params string[] options)
    {
        ValidateOptions(options, correctOptionIndex);
        using var transaction = _connection.BeginTransaction();
        try
        {
            using var command = _connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = "INSERT INTO Question (SubjectId, Content, Explanation, CreatedAt, UpdatedAt) VALUES (@subjectId, @content, @explanation, @now, @now);";
            command.Parameters.AddWithValue("@subjectId", subjectId);
            command.Parameters.AddWithValue("@content", content);
            command.Parameters.AddWithValue("@explanation", (object?)explanation ?? DBNull.Value);
            command.Parameters.AddWithValue("@now", DateTime.UtcNow.ToString("O"));
            command.ExecuteNonQuery();

            using var idCommand = _connection.CreateCommand();
            idCommand.Transaction = transaction;
            idCommand.CommandText = "SELECT last_insert_rowid();";
            var questionId = Convert.ToInt32(idCommand.ExecuteScalar()!);

            using var optionCommand = _connection.CreateCommand();
            optionCommand.Transaction = transaction;
            optionCommand.CommandText = "INSERT INTO AnswerOption (QuestionId, Content, IsCorrect, DisplayOrder) VALUES (@questionId, @content, @isCorrect, @displayOrder);";
            for (var i = 0; i < options.Length; i++)
            {
                optionCommand.Parameters.Clear();
                optionCommand.Parameters.AddWithValue("@questionId", questionId);
                optionCommand.Parameters.AddWithValue("@content", options[i]);
                optionCommand.Parameters.AddWithValue("@isCorrect", i == correctOptionIndex ? 1 : 0);
                optionCommand.Parameters.AddWithValue("@displayOrder", i + 1);
                optionCommand.ExecuteNonQuery();
            }
            transaction.Commit();
            return questionId;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public void Update(int questionId, string content, string? explanation, int correctOptionIndex, params string[] options)
    {
        ValidateOptions(options, correctOptionIndex);
        using var transaction = _connection.BeginTransaction();
        try
        {
            using var command = _connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = "UPDATE Question SET Content = @content, Explanation = @explanation, UpdatedAt = @now WHERE QuestionId = @questionId;";
            command.Parameters.AddWithValue("@questionId", questionId);
            command.Parameters.AddWithValue("@content", content);
            command.Parameters.AddWithValue("@explanation", (object?)explanation ?? DBNull.Value);
            command.Parameters.AddWithValue("@now", DateTime.UtcNow.ToString("O"));
            command.ExecuteNonQuery();

            using var deleteOptions = _connection.CreateCommand();
            deleteOptions.Transaction = transaction;
            deleteOptions.CommandText = "DELETE FROM AnswerOption WHERE QuestionId = @questionId;";
            deleteOptions.Parameters.AddWithValue("@questionId", questionId);
            deleteOptions.ExecuteNonQuery();

            using var optionCommand = _connection.CreateCommand();
            optionCommand.Transaction = transaction;
            optionCommand.CommandText = "INSERT INTO AnswerOption (QuestionId, Content, IsCorrect, DisplayOrder) VALUES (@questionId, @content, @isCorrect, @displayOrder);";
            for (var i = 0; i < options.Length; i++)
            {
                optionCommand.Parameters.Clear();
                optionCommand.Parameters.AddWithValue("@questionId", questionId);
                optionCommand.Parameters.AddWithValue("@content", options[i]);
                optionCommand.Parameters.AddWithValue("@isCorrect", i == correctOptionIndex ? 1 : 0);
                optionCommand.Parameters.AddWithValue("@displayOrder", i + 1);
                optionCommand.ExecuteNonQuery();
            }

            // Editing options may change the correct answer: reset progress for this question.
            using var deleteProgress = _connection.CreateCommand();
            deleteProgress.Transaction = transaction;
            deleteProgress.CommandText = "DELETE FROM QuestionProgress WHERE QuestionId = @questionId;";
            deleteProgress.Parameters.AddWithValue("@questionId", questionId);
            deleteProgress.ExecuteNonQuery();

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public void Delete(int questionId)
    {
        using var transaction = _connection.BeginTransaction();
        try
        {
            using var command = _connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = "DELETE FROM Question WHERE QuestionId = @questionId;";
            command.Parameters.AddWithValue("@questionId", questionId);
            command.ExecuteNonQuery();
            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    /// <summary>Xoá nhiều câu trong một transaction, kèm lựa chọn và tiến độ của chúng.</summary>
    public void DeleteMany(IReadOnlyCollection<int> questionIds)
    {
        ArgumentNullException.ThrowIfNull(questionIds);
        if (questionIds.Count == 0)
        {
            return;
        }

        using var transaction = _connection.BeginTransaction();
        try
        {
            // SQLite giới hạn số tham số, nên chia lô thay vì nhét hết id vào một IN (...).
            foreach (var chunk in Chunk(questionIds, 400))
            {
                var names = new List<string>(chunk.Count);
                for (var i = 0; i < chunk.Count; i++)
                {
                    names.Add($"@q{i}");
                }

                var list = string.Join(", ", names);
                foreach (var table in new[] { "QuestionProgress", "AnswerOption" })
                {
                    using var child = _connection.CreateCommand();
                    child.Transaction = transaction;
                    child.CommandText = $"DELETE FROM {table} WHERE QuestionId IN ({list});";
                    for (var i = 0; i < chunk.Count; i++)
                    {
                        child.Parameters.AddWithValue($"@q{i}", chunk[i]);
                    }

                    child.ExecuteNonQuery();
                }

                using var command = _connection.CreateCommand();
                command.Transaction = transaction;
                command.CommandText = $"DELETE FROM Question WHERE QuestionId IN ({list});";
                for (var i = 0; i < chunk.Count; i++)
                {
                    command.Parameters.AddWithValue($"@q{i}", chunk[i]);
                }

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

    private static IEnumerable<List<int>> Chunk(IReadOnlyCollection<int> ids, int size)
    {
        var buffer = new List<int>(size);
        foreach (var id in ids)
        {
            buffer.Add(id);
            if (buffer.Count == size)
            {
                yield return buffer;
                buffer = new List<int>(size);
            }
        }

        if (buffer.Count > 0)
        {
            yield return buffer;
        }
    }

    public static void ValidateOptions(string[] options, int correctOptionIndex)
    {
        if (options is null || options.Length != 4)
        {
            throw new ArgumentException("Each question must have exactly 4 options.", nameof(options));
        }
        if (correctOptionIndex < 0 || correctOptionIndex >= options.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(correctOptionIndex), "correctOptionIndex must be in range 0..3.");
        }
        foreach (var option in options)
        {
            if (string.IsNullOrWhiteSpace(option) || option.Length > 1000)
            {
                throw new ArgumentException("Each option must not be empty and at most 1000 characters.", nameof(options));
            }
        }
    }
}
