using Microsoft.Data.Sqlite;
using MyStudyApp.Core.Models;
using MyStudyApp.Core.Study;

namespace MyStudyApp.Data.Queries;

/// <summary>Truy vấn danh mục cho UI: bảng môn, danh sách câu, và nạp câu cho một lượt học.</summary>
public sealed class CatalogQueries
{
    private readonly SqliteConnection _connection;

    public CatalogQueries(SqliteConnection connection)
    {
        _connection = connection;
    }

    public List<SubjectStats> ListSubjectStats()
    {
        using var command = _connection.CreateCommand();
        command.CommandText = @"
            SELECT s.SubjectId,
                   s.Name,
                   COALESCE(SUM(CASE WHEN qp.Status = 'Correct' THEN 1 ELSE 0 END), 0) AS CorrectCount,
                   COALESCE(SUM(CASE WHEN qp.Status = 'Incorrect' THEN 1 ELSE 0 END), 0) AS IncorrectCount,
                   COUNT(q.QuestionId) AS TotalQuestions
            FROM Subject s
            LEFT JOIN Question q ON q.SubjectId = s.SubjectId
            LEFT JOIN QuestionProgress qp ON qp.QuestionId = q.QuestionId
            GROUP BY s.SubjectId, s.Name
            ORDER BY s.Name COLLATE NOCASE;";

        var result = new List<SubjectStats>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            result.Add(new SubjectStats
            {
                SubjectId = reader.GetInt32(0),
                Name = reader.GetString(1),
                CorrectCount = reader.GetInt32(2),
                IncorrectCount = reader.GetInt32(3),
                TotalQuestions = reader.GetInt32(4)
            });
        }

        return result;
    }

    public bool SubjectNameExists(string name, int? excludeSubjectId = null)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = excludeSubjectId is null
            ? "SELECT COUNT(1) FROM Subject WHERE Name = @name COLLATE NOCASE;"
            : "SELECT COUNT(1) FROM Subject WHERE Name = @name COLLATE NOCASE AND SubjectId <> @exclude;";
        command.Parameters.AddWithValue("@name", (name ?? string.Empty).Trim());
        if (excludeSubjectId is not null)
        {
            command.Parameters.AddWithValue("@exclude", excludeSubjectId.Value);
        }

        return Convert.ToInt32(command.ExecuteScalar()!) > 0;
    }

    /// <summary>Id của toàn bộ câu thuộc các môn đã chọn (dùng cho multi-select khi xoá/xuất).</summary>
    public List<int> ListQuestionIdsBySubjects(IReadOnlyCollection<int> subjectIds)
    {
        ArgumentNullException.ThrowIfNull(subjectIds);
        if (subjectIds.Count == 0)
        {
            return new List<int>();
        }

        using var command = _connection.CreateCommand();
        var parameters = new List<string>(subjectIds.Count);
        var index = 0;
        foreach (var subjectId in subjectIds)
        {
            var name = $"@s{index++}";
            parameters.Add(name);
            command.Parameters.AddWithValue(name, subjectId);
        }

        command.CommandText = $"SELECT QuestionId FROM Question WHERE SubjectId IN ({string.Join(", ", parameters)});";
        var result = new List<int>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            result.Add(reader.GetInt32(0));
        }

        return result;
    }

    /// <summary>Nạp (QuestionId, Status) của toàn bộ câu thuộc một môn — đầu vào cho QuizSelector.</summary>
    public List<QuizCandidate> GetCandidates(int subjectId)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = @"
            SELECT q.QuestionId, qp.Status
            FROM Question q
            LEFT JOIN QuestionProgress qp ON qp.QuestionId = q.QuestionId
            WHERE q.SubjectId = @subjectId;";
        command.Parameters.AddWithValue("@subjectId", subjectId);

        var result = new List<QuizCandidate>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            var id = reader.GetInt32(0);
            var status = reader.IsDBNull(1) ? QuestionStatus.Unanswered : QuestionStatusExtensions.FromStorageValue(reader.GetString(1));
            result.Add(new QuizCandidate(id, status));
        }

        return result;
    }

    /// <summary>Nạp đầy đủ câu hỏi (kèm 4 lựa chọn) theo đúng thứ tự id truyền vào.</summary>
    public List<Question> GetQuestions(IReadOnlyList<int> questionIds)
    {
        ArgumentNullException.ThrowIfNull(questionIds);
        if (questionIds.Count == 0)
        {
            return new List<Question>();
        }

        var parameters = new List<string>(questionIds.Count);
        var parameterValues = new List<int>(questionIds.Count);
        using var command = _connection.CreateCommand();
        for (var i = 0; i < questionIds.Count; i++)
        {
            var name = $"@id{i}";
            parameters.Add(name);
            parameterValues.Add(questionIds[i]);
            command.Parameters.AddWithValue(name, questionIds[i]);
        }

        command.CommandText = $@"
            SELECT QuestionId, SubjectId, Content, Explanation, CreatedAt, UpdatedAt
            FROM Question
            WHERE QuestionId IN ({string.Join(", ", parameters)});";

        var byId = new Dictionary<int, Question>();
        using (var reader = command.ExecuteReader())
        {
            while (reader.Read())
            {
                var question = new Question
                {
                    QuestionId = reader.GetInt32(0),
                    SubjectId = reader.GetInt32(1),
                    Content = reader.GetString(2),
                    Explanation = reader.IsDBNull(3) ? null : reader.GetString(3),
                    CreatedAt = DateTime.TryParse(reader.GetString(4), out var created) ? created : default,
                    UpdatedAt = DateTime.TryParse(reader.GetString(5), out var updated) ? updated : default
                };
                byId[question.QuestionId] = question;
            }
        }

        using (var optionCommand = _connection.CreateCommand())
        {
            optionCommand.CommandText = $@"
                SELECT AnswerOptionId, QuestionId, Content, IsCorrect, DisplayOrder
                FROM AnswerOption
                WHERE QuestionId IN ({string.Join(", ", parameters)})
                ORDER BY QuestionId, DisplayOrder;";
            foreach (var name in parameters)
            {
                optionCommand.Parameters.AddWithValue(name, command.Parameters[name].Value);
            }

            using var reader = optionCommand.ExecuteReader();
            while (reader.Read())
            {
                if (!byId.TryGetValue(reader.GetInt32(1), out var question))
                {
                    continue;
                }

                question.Options.Add(new AnswerOption
                {
                    AnswerOptionId = reader.GetInt32(0),
                    QuestionId = reader.GetInt32(1),
                    Content = reader.GetString(2),
                    IsCorrect = reader.GetInt32(3) == 1,
                    DisplayOrder = reader.GetInt32(4)
                });
            }
        }

        var ordered = new List<Question>(questionIds.Count);
        foreach (var id in questionIds)
        {
            if (byId.TryGetValue(id, out var question))
            {
                ordered.Add(question);
            }
        }

        return ordered;
    }

    /// <summary>Một câu hỏi đầy đủ theo id (dùng cho editor).</summary>
    public Question? GetQuestion(int questionId) => GetQuestions(new[] { questionId }).FirstOrDefault();

    public List<QuestionListItem> ListQuestions(int? subjectId, string? searchTerm)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = @"
            SELECT q.QuestionId, q.SubjectId, s.Name, q.Content, qp.Status, ao.Content, ao.DisplayOrder
            FROM Question q
            JOIN Subject s ON s.SubjectId = q.SubjectId
            LEFT JOIN QuestionProgress qp ON qp.QuestionId = q.QuestionId
            LEFT JOIN AnswerOption ao ON ao.QuestionId = q.QuestionId AND ao.IsCorrect = 1
            WHERE (@subjectId IS NULL OR q.SubjectId = @subjectId)
              AND (@term IS NULL OR q.Content LIKE @term COLLATE NOCASE)
            ORDER BY s.Name COLLATE NOCASE, q.QuestionId DESC;";
        command.Parameters.AddWithValue("@subjectId", (object?)subjectId ?? DBNull.Value);
        var term = string.IsNullOrWhiteSpace(searchTerm) ? null : $"%{searchTerm.Trim()}%";
        command.Parameters.AddWithValue("@term", (object?)term ?? DBNull.Value);

        var result = new List<QuestionListItem>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            var status = reader.IsDBNull(4) ? string.Empty : reader.GetString(4);
            var parsed = QuestionStatusExtensions.FromStorageValue(status);
            var optionOrder = reader.IsDBNull(6) ? 0 : reader.GetInt32(6);
            result.Add(new QuestionListItem
            {
                QuestionId = reader.GetInt32(0),
                SubjectId = reader.GetInt32(1),
                SubjectName = reader.GetString(2),
                Content = reader.GetString(3),
                StatusText = parsed == QuestionStatus.Unanswered ? "Unanswered" : parsed.ToStorageValue(),
                CorrectLetter = optionOrder > 0 ? QuestionValidator.OptionLetter(optionOrder - 1) : string.Empty,
                CorrectOptionText = reader.IsDBNull(5) ? string.Empty : reader.GetString(5),
                IsCorrect = parsed == QuestionStatus.Correct,
                IsIncorrect = parsed == QuestionStatus.Incorrect
            });
        }

        return result;
    }
}
