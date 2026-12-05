using Microsoft.Data.Sqlite;
using MyStudyApp.Core.Study;

namespace MyStudyApp.Data.Repositories;

/// <summary>
/// Ghi tiến độ học vào bảng QuestionProgress (mỗi câu một bản ghi, upsert).
/// Cài đặt <see cref="IProgressStore"/> cho tầng Core.
/// </summary>
public sealed class ProgressRepository : IProgressStore
{
    private readonly SqliteConnection _connection;

    public ProgressRepository(SqliteConnection connection)
    {
        _connection = connection;
    }

    public void Save(int questionId, QuestionStatus status, DateTime answeredAtUtc)
    {
        if (status == QuestionStatus.Unanswered)
        {
            throw new ArgumentOutOfRangeException(nameof(status), "Unanswered không được lưu; hãy xóa bản ghi nếu cần.");
        }

        using var command = _connection.CreateCommand();
        command.CommandText = @"
            INSERT INTO QuestionProgress (QuestionId, Status, LastAnsweredAt)
            VALUES (@questionId, @status, @answeredAt)
            ON CONFLICT(QuestionId) DO UPDATE SET
                Status = excluded.Status,
                LastAnsweredAt = excluded.LastAnsweredAt;";
        command.Parameters.AddWithValue("@questionId", questionId);
        command.Parameters.AddWithValue("@status", status.ToStorageValue());
        command.Parameters.AddWithValue("@answeredAt", answeredAtUtc.ToString("O"));
        command.ExecuteNonQuery();
    }

    /// <summary>Xóa tiến độ (đưa câu về Unanswered).</summary>
    public void Clear(int questionId)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = "DELETE FROM QuestionProgress WHERE QuestionId = @questionId;";
        command.Parameters.AddWithValue("@questionId", questionId);
        command.ExecuteNonQuery();
    }
}
