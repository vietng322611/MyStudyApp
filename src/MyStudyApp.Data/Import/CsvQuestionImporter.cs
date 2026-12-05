using MyStudyApp.Core.Study;
using MyStudyApp.Core.Validation;

namespace MyStudyApp.Data.Import;

/// <summary>Một dòng đã đọc và validate, sẵn sàng để ghi hoặc báo lỗi.</summary>
public sealed class ImportRowResult
{
    public ImportRowResult(int lineNumber, IReadOnlyList<ValidationError> errors)
    {
        LineNumber = lineNumber;
        Errors = errors;
    }

    public int LineNumber { get; }

    public IReadOnlyList<ValidationError> Errors { get; }

    public bool IsValid => Errors.Count == 0;

    public string? SubjectName { get; init; }

    public string? Content { get; init; }

    public string? Explanation { get; init; }

    public string? OptionA { get; init; }

    public string? OptionB { get; init; }

    public string? OptionC { get; init; }

    public string? OptionD { get; init; }

    public int CorrectIndex { get; init; }

    public string ErrorText => IsValid ? string.Empty : string.Join(" ", Errors.Select(e => e.Message));

    public string PreviewText => Content ?? string.Empty;

    public string CorrectLetter => IsValid ? QuestionValidator.OptionLetter(CorrectIndex) : string.Empty;

    public string OptionsText => IsValid
        ? $"A. {OptionA}\nB. {OptionB}\nC. {OptionC}\nD. {OptionD}"
        : string.Empty;
}

/// <summary>Kết quả đọc file: tổng số dòng, số hợp lệ, số lỗi và danh sách dòng.</summary>
public sealed class ImportPreview
{
    public ImportPreview(IReadOnlyList<ImportRowResult> rows)
    {
        Rows = rows;
    }

    public IReadOnlyList<ImportRowResult> Rows { get; }

    public int TotalRows => Rows.Count;

    public int ValidCount => Rows.Count(r => r.IsValid);

    public int ErrorCount => Rows.Count(r => !r.IsValid);

    public bool CanImport => TotalRows > 0 && ErrorCount == 0;
}

/// <summary>
/// Đọc CSV theo template: Subject, Question, OptionA, OptionB, OptionC, OptionD, CorrectOption, Explanation.
/// Import all-or-nothing: chỉ ghi khi toàn bộ dòng hợp lệ.
/// </summary>
public static class CsvQuestionImporter
{
    private static readonly string[] RequiredHeaders =
    {
        "subject", "question", "optiona", "optionb", "optionc", "optiond", "correctoption"
    };

    public static ImportPreview Read(string text)
    {
        var rows = CsvParser.Parse(text);
        return ReadRows(rows.Select(r => (r.LineNumber, r.Fields)));
    }

    /// <summary>Đọc từ danh sách dòng thô (dùng chung cho CSV và XLSX). Header bắt buộc ở dòng đầu tiên.</summary>
    public static ImportPreview ReadRows(IEnumerable<(int LineNumber, IReadOnlyList<string> Fields)> source)
    {
        var rows = source.ToList();
        if (rows.Count == 0)
        {
            return new ImportPreview(Array.Empty<ImportRowResult>());
        }

        var header = rows[0].Fields.Select(NormalizeHeader).ToList();
        var missing = RequiredHeaders.Where(h => !header.Contains(h)).ToList();
        if (missing.Count > 0)
        {
            var message = $"Missing required column(s): {string.Join(", ", missing)}.";
            return new ImportPreview(new[]
            {
                new ImportRowResult(rows[0].LineNumber, new[] { new ValidationError("header", message) })
            });
        }

        int Index(string name) => header.IndexOf(name);
        var subjectIndex = Index("subject");
        var questionIndex = Index("question");
        var optionsIndex = new[] { Index("optiona"), Index("optionb"), Index("optionc"), Index("optiond") };
        var correctIndex = Index("correctoption");
        var explanationIndex = Index("explanation");

        var results = new List<ImportRowResult>(Math.Max(rows.Count - 1, 0));
        foreach (var row in rows.Skip(1))
        {
            results.Add(ReadRow(row.LineNumber, row.Fields, subjectIndex, questionIndex, optionsIndex, correctIndex, explanationIndex));
        }

        return new ImportPreview(results);
    }

    private static ImportRowResult ReadRow(
        int lineNumber,
        IReadOnlyList<string> fields,
        int subjectIndex,
        int questionIndex,
        int[] optionsIndex,
        int correctIndex,
        int explanationIndex)
    {
        string Field(int index) => index >= 0 && index < fields.Count ? fields[index] : string.Empty;

        var subject = Field(subjectIndex);
        var content = Field(questionIndex);
        var options = optionsIndex.Select(Field).ToArray();
        var correctText = Field(correctIndex).Trim().ToUpperInvariant();
        var explanation = explanationIndex >= 0 ? Field(explanationIndex) : string.Empty;

        var errors = new List<ValidationError>();
        errors.AddRange(QuestionValidator.ValidateContent(content).Errors);
        errors.AddRange(QuestionValidator.ValidateExplanation(explanation).Errors);

        var correctIndexValue = correctText switch
        {
            "A" => 0,
            "B" => 1,
            "C" => 2,
            "D" => 3,
            _ => -1
        };

        if (correctIndexValue < 0)
        {
            errors.Add(new ValidationError("correctOption", "CorrectOption must be A, B, C or D."));
        }

        errors.AddRange(QuestionValidator.ValidateOptions(options, correctIndexValue < 0 ? null : correctIndexValue).Errors);

        var subjectResult = QuestionValidator.ValidateSubjectName(subject);
        if (!subjectResult.IsValid)
        {
            errors.AddRange(subjectResult.Errors);
        }

        return new ImportRowResult(lineNumber, errors)
        {
            SubjectName = subject.Trim(),
            Content = content.Trim(),
            Explanation = string.IsNullOrWhiteSpace(explanation) ? null : explanation.Trim(),
            OptionA = options[0],
            OptionB = options[1],
            OptionC = options[2],
            OptionD = options[3],
            CorrectIndex = Math.Max(correctIndexValue, 0)
        };
    }

    private static string NormalizeHeader(string header)
        => new string(header.Where(c => !char.IsWhiteSpace(c)).ToArray()).Trim().ToLowerInvariant();
}
