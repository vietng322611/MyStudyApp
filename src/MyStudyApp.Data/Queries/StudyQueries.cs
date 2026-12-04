using Microsoft.Data.Sqlite;

namespace MyStudyApp.Data.Queries;

public sealed class StudyQueries
{
    private readonly SqliteConnection _connection;

    public StudyQueries(SqliteConnection connection)
    {
        _connection = connection;
    }

    /// <summary>Random selection of up to <paramref name="count"/> question ids for a subject.</summary>
    public List<int> SelectRandom(int subjectId, int count)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = "SELECT QuestionId FROM Question WHERE SubjectId = @subjectId ORDER BY RANDOM() LIMIT @count;";
        command.Parameters.AddWithValue("@subjectId", subjectId);
        command.Parameters.AddWithValue("@count", count);
        using var reader = command.ExecuteReader();
        var result = new List<int>();
        while (reader.Read())
        {
            result.Add(reader.GetInt32(0));
        }
        return result;
    }

    /// <summary>
    /// Review priority: (Wrong ∪ Unanswered) first, then Correct to fill up to count.
    /// Unanswered = no QuestionProgress row.
    /// </summary>
    public List<int> SelectForSession(int subjectId, int count)
    {
        var result = new List<int>();
        var picked = new HashSet<int>();

        // Step 1: random selection of (Wrong ∪ Unanswered).
        using (var command = _connection.CreateCommand())
        {
            command.CommandText = @"
                SELECT q.QuestionId
                FROM Question q
                LEFT JOIN QuestionProgress qp ON qp.QuestionId = q.QuestionId
                WHERE q.SubjectId = @subjectId
                  AND (qp.Status IS NULL OR qp.Status = 'Incorrect')
                ORDER BY RANDOM();";
            command.Parameters.AddWithValue("@subjectId", subjectId);
            using var reader = command.ExecuteReader();
            while (reader.Read() && result.Count < count)
            {
                var id = reader.GetInt32(0);
                picked.Add(id);
                result.Add(id);
            }
        }

        // Step 2: fill remaining slots with Correct questions (skip already picked).
        if (result.Count < count)
        {
            using (var command = _connection.CreateCommand())
            {
                command.CommandText = @"
                    SELECT q.QuestionId
                    FROM Question q
                    JOIN QuestionProgress qp ON qp.QuestionId = q.QuestionId
                    WHERE q.SubjectId = @subjectId
                      AND qp.Status = 'Correct';";
                command.Parameters.AddWithValue("@subjectId", subjectId);
                using var reader = command.ExecuteReader();
                while (reader.Read() && result.Count < count)
                {
                    var id = reader.GetInt32(0);
                    if (!picked.Contains(id))
                    {
                        picked.Add(id);
                        result.Add(id);
                    }
                }
            }
        }

        return result;
    }
}
