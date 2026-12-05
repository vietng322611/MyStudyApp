namespace MyStudyApp.Core.Study;

/// <summary>Chế độ chọn câu trong Study Setup.</summary>
public enum StudyMode
{
    /// <summary>Random: trộn đều toàn bộ câu của môn.</summary>
    Random = 0,

    /// <summary>Review priority: Sai/Chưa trước, thiếu thì bổ sung từ Đúng.</summary>
    ReviewPriority = 1
}
