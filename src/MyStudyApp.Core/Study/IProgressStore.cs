namespace MyStudyApp.Core.Study;

/// <summary>
/// Cổng ghi tiến độ do tầng Data cài đặt (upsert QuestionProgress).
/// Core không tham chiếu Data nên chỉ định nghĩa hợp đồng.
/// </summary>
public interface IProgressStore
{
    /// <summary>Ghi đè trạng thái mới nhất cho câu hỏi (mỗi câu chỉ giữ một bản ghi).</summary>
    void Save(int questionId, QuestionStatus status, DateTime answeredAtUtc);
}
