using MyStudyApp.Core.Validation;

namespace MyStudyApp.Core.Study;

/// <summary>
/// Plan item 12 — validation câu hỏi và tên môn. Trả về lỗi có cấu trúc, không ném exception,
/// để UI hiển thị dưới từng field.
/// </summary>
public static class QuestionValidator
{
    public const int RequiredOptionCount = 4;
    public const int MaxContentLength = 2000;
    public const int MaxOptionLength = 1000;
    public const int MaxExplanationLength = 5000;
    public const int MaxSubjectNameLength = 200;

    public const string FieldContent = "content";
    public const string FieldExplanation = "explanation";
    public const string FieldOptions = "options";
    public const string FieldCorrectOption = "correctOption";
    public const string FieldSubjectName = "subjectName";

    public static ValidationResult ValidateContent(string? content)
    {
        var errors = new List<ValidationError>();
        var value = (content ?? string.Empty).Trim();

        if (value.Length == 0)
        {
            errors.Add(new ValidationError(FieldContent, "Question text is required."));
        }
        else if (value.Length > MaxContentLength)
        {
            errors.Add(new ValidationError(FieldContent, $"Question text must be {MaxContentLength} characters or fewer."));
        }

        return ValidationResult.From(errors);
    }

    public static ValidationResult ValidateExplanation(string? explanation)
    {
        var value = (explanation ?? string.Empty).Trim();
        return value.Length > MaxExplanationLength
            ? ValidationResult.Invalid(new ValidationError(FieldExplanation, $"Explanation must be {MaxExplanationLength} characters or fewer."))
            : ValidationResult.Valid();
    }

    public static ValidationResult ValidateOptions(IReadOnlyList<string?>? options, int? correctIndex)
    {
        var errors = new List<ValidationError>();
        var count = options?.Count ?? 0;

        if (count != RequiredOptionCount)
        {
            errors.Add(new ValidationError(FieldOptions, $"Exactly {RequiredOptionCount} options (A–D) are required."));
        }

        for (var i = 0; i < Math.Min(count, RequiredOptionCount); i++)
        {
            var value = (options![i] ?? string.Empty).Trim();
            if (value.Length == 0)
            {
                errors.Add(new ValidationError(OptionField(i), "This option is required."));
            }
            else if (value.Length > MaxOptionLength)
            {
                errors.Add(new ValidationError(OptionField(i), $"Option must be {MaxOptionLength} characters or fewer."));
            }
        }

        if (correctIndex is null || correctIndex < 0 || correctIndex >= RequiredOptionCount)
        {
            errors.Add(new ValidationError(FieldCorrectOption, "Select exactly one correct answer."));
        }

        return ValidationResult.From(errors);
    }

    /// <summary>Validate toàn bộ một câu hỏi mới/đã sửa.</summary>
    public static ValidationResult ValidateQuestion(string? content, string? explanation, IReadOnlyList<string?>? options, int? correctIndex)
    {
        var errors = new List<ValidationError>();
        errors.AddRange(ValidateContent(content).Errors);
        errors.AddRange(ValidateExplanation(explanation).Errors);
        errors.AddRange(ValidateOptions(options, correctIndex).Errors);
        return ValidationResult.From(errors);
    }

    public static ValidationResult ValidateSubjectName(string? name)
    {
        var value = (name ?? string.Empty).Trim();
        if (value.Length == 0)
        {
            return ValidationResult.Invalid(new ValidationError(FieldSubjectName, "Subject name is required."));
        }

        return value.Length > MaxSubjectNameLength
            ? ValidationResult.Invalid(new ValidationError(FieldSubjectName, $"Subject name must be {MaxSubjectNameLength} characters or fewer."))
            : ValidationResult.Valid();
    }

    /// <summary>Kiểm tra trùng tên môn (không phân biệt hoa thường, sau trim). Trả về lỗi nếu tên đã tồn tại.</summary>
    public static ValidationResult ValidateSubjectNameUnique(string? name, IEnumerable<string> existingNames)
    {
        ArgumentNullException.ThrowIfNull(existingNames);

        var baseResult = ValidateSubjectName(name);
        if (!baseResult.IsValid)
        {
            return baseResult;
        }

        var candidate = name!.Trim();
        return existingNames.Any(existing => string.Equals((existing ?? string.Empty).Trim(), candidate, StringComparison.OrdinalIgnoreCase))
            ? ValidationResult.Invalid(new ValidationError(FieldSubjectName, "A subject with this name already exists."))
            : ValidationResult.Valid();
    }

    public static string OptionField(int zeroBasedIndex) => $"option{zeroBasedIndex}";

    public static string OptionLetter(int zeroBasedIndex) => ((char)('A' + zeroBasedIndex)).ToString();
}
