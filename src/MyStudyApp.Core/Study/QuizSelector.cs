namespace MyStudyApp.Core.Study;

/// <summary>Một câu hỏi kèm trạng thái hiện tại, dùng làm đầu vào cho việc chọn câu.</summary>
public readonly record struct QuizCandidate(int QuestionId, QuestionStatus Status);

/// <summary>
/// Plan item 9 — chọn câu cho một lượt học.
/// Ưu tiên ôn tập: trộn ngẫu nhiên (Incorrect ∪ Unanswered) lấy trước, thiếu thì bổ sung từ Correct.
/// Mỗi câu xuất hiện đúng một lần trong lượt; số câu bị kẹp theo số câu thực có.
/// </summary>
public static class QuizSelector
{
    /// <summary>Random toàn bộ: trộn đều mọi câu, không quan tâm trạng thái.</summary>
    public static IReadOnlyList<int> SelectRandom(IReadOnlyList<int> questionIds, int count, Random? random = null)
    {
        ArgumentNullException.ThrowIfNull(questionIds);
        return SelectRandomCore(Distinct(questionIds), count, random ?? Random.Shared);
    }

    /// <summary>Ưu tiên ôn tập: Sai/Chưa trước, sau đó bổ sung từ Đúng.</summary>
    public static IReadOnlyList<int> SelectReviewPriority(IReadOnlyList<QuizCandidate> candidates, int count, Random? random = null)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        return SelectReviewPriorityCore(Normalize(candidates), count, random ?? Random.Shared);
    }

    /// <summary>Chọn theo chế độ của lượt học.</summary>
    public static IReadOnlyList<int> Select(StudyMode mode, IReadOnlyList<QuizCandidate> candidates, int count, Random? random = null)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        var normalized = Normalize(candidates);

        return mode switch
        {
            StudyMode.Random => SelectRandomCore(normalized.Select(c => c.QuestionId).ToList(), count, random ?? Random.Shared),
            StudyMode.ReviewPriority => SelectReviewPriorityCore(normalized, count, random ?? Random.Shared),
            _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "Chế độ học không hợp lệ.")
        };
    }

    private static IReadOnlyList<int> SelectReviewPriorityCore(IReadOnlyList<QuizCandidate> candidates, int count, Random random)
    {
        if (count <= 0 || candidates.Count == 0)
        {
            return Array.Empty<int>();
        }

        var priority = new List<int>();
        var correct = new List<int>();
        foreach (var candidate in candidates)
        {
            if (candidate.Status == QuestionStatus.Correct)
            {
                correct.Add(candidate.QuestionId);
            }
            else
            {
                priority.Add(candidate.QuestionId);
            }
        }

        Shuffle(priority, random);
        Shuffle(correct, random);

        var take = Math.Min(count, candidates.Count);
        var result = new List<int>(take);
        result.AddRange(priority.Take(take));

        if (result.Count < take)
        {
            result.AddRange(correct.Take(take - result.Count));
        }

        return result;
    }

    private static IReadOnlyList<int> SelectRandomCore(IReadOnlyList<int> questionIds, int count, Random random)
    {
        if (count <= 0 || questionIds.Count == 0)
        {
            return Array.Empty<int>();
        }

        var pool = new List<int>(questionIds);
        Shuffle(pool, random);
        return pool.Take(Math.Min(count, pool.Count)).ToList();
    }

    /// <summary>Bỏ câu trùng; nếu một câu vừa Correct vừa Sai/Chưa thì lấy trạng thái ưu tiên hơn.</summary>
    private static List<QuizCandidate> Normalize(IReadOnlyList<QuizCandidate> candidates)
    {
        var byId = new Dictionary<int, QuestionStatus>();
        var order = new List<int>();

        foreach (var candidate in candidates)
        {
            if (!byId.TryGetValue(candidate.QuestionId, out var existing))
            {
                byId[candidate.QuestionId] = candidate.Status;
                order.Add(candidate.QuestionId);
                continue;
            }

            if (existing == QuestionStatus.Correct && candidate.Status != QuestionStatus.Correct)
            {
                byId[candidate.QuestionId] = candidate.Status;
            }
        }

        var result = new List<QuizCandidate>(order.Count);
        foreach (var id in order)
        {
            result.Add(new QuizCandidate(id, byId[id]));
        }

        return result;
    }

    private static List<int> Distinct(IReadOnlyList<int> ids)
    {
        var seen = new HashSet<int>();
        var result = new List<int>(ids.Count);
        foreach (var id in ids)
        {
            if (seen.Add(id))
            {
                result.Add(id);
            }
        }

        return result;
    }

    private static void Shuffle<T>(IList<T> items, Random random)
    {
        for (var i = items.Count - 1; i > 0; i--)
        {
            var j = random.Next(i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }
    }
}
