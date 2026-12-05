using System.Globalization;

namespace MyStudyApp.Core.Validation;

/// <summary>Một lỗi hợp lệ gắn với tên trường để UI hiển thị dưới đúng field.</summary>
public readonly record struct ValidationError(string Field, string Message);

/// <summary>Kết quả hợp lệ: danh sách lỗi rỗng = hợp lệ.</summary>
public sealed class ValidationResult
{
    private static readonly ValidationResult ValidInstance = new(Array.Empty<ValidationError>());

    private ValidationResult(IReadOnlyList<ValidationError> errors)
    {
        Errors = errors;
    }

    public IReadOnlyList<ValidationError> Errors { get; }

    public bool IsValid => Errors.Count == 0;

    public static ValidationResult Valid() => ValidInstance;

    public static ValidationResult Invalid(params ValidationError[] errors) => new(errors);

    public static ValidationResult From(IReadOnlyList<ValidationError> errors) => errors.Count == 0 ? Valid() : new(errors);

    public bool HasError(string field) => Errors.Any(e => string.Equals(e.Field, field, StringComparison.Ordinal));

    public string? FirstMessage(string field) => Errors.FirstOrDefault(e => string.Equals(e.Field, field, StringComparison.Ordinal) && !string.IsNullOrEmpty(e.Message)).Message;

    public override string ToString() => IsValid
        ? "Valid"
        : string.Join("; ", Errors.Select(e => string.Create(CultureInfo.InvariantCulture, $"{e.Field}: {e.Message}")));
}
