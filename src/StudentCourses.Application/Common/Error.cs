using System.Collections.ObjectModel;

namespace StudentCourses.Application.Common;

/// <summary>
/// An expected business failure (ADR-05). Created only through the factory methods so that
/// <see cref="FieldErrors"/> exists only on <see cref="ErrorType.Validation"/> errors.
/// </summary>
public sealed class Error
{
    public const string ValidationCode = "validation_failed";
    public const string ValidationMessage = "One or more validation errors occurred.";

    private Error(ErrorType type, string code, string message, IReadOnlyDictionary<string, string[]>? fieldErrors)
    {
        Type = type;
        Code = code;
        Message = message;
        FieldErrors = fieldErrors;
    }

    public ErrorType Type { get; }

    /// <summary>Stable machine-readable code, e.g. <c>student.email_taken</c>.</summary>
    public string Code { get; }

    /// <summary>Human-readable message, safe to return to clients.</summary>
    public string Message { get; }

    /// <summary>Per-field messages; non-null only when <see cref="Type"/> is <see cref="ErrorType.Validation"/>.</summary>
    public IReadOnlyDictionary<string, string[]>? FieldErrors { get; }

    public static Error NotFound(string code, string message) => new(ErrorType.NotFound, Required(code), Required(message), null);

    public static Error Conflict(string code, string message) => new(ErrorType.Conflict, Required(code), Required(message), null);

    /// <summary>
    /// Validation failure carrying every invalid field (AC-ST-03). Requires at least one field with at least one
    /// message. The input is copied, so later changes by the caller do not affect the error.
    /// </summary>
    public static Error Validation(IReadOnlyDictionary<string, string[]> fieldErrors)
    {
        ArgumentNullException.ThrowIfNull(fieldErrors);

        if (fieldErrors.Count == 0)
        {
            throw new ArgumentException("At least one field error is required.", nameof(fieldErrors));
        }

        var copy = new Dictionary<string, string[]>(fieldErrors.Count, StringComparer.Ordinal);
        foreach (var (field, messages) in fieldErrors)
        {
            if (string.IsNullOrWhiteSpace(field) || messages is null || messages.Length == 0)
            {
                throw new ArgumentException("Each field error needs a field name and at least one message.", nameof(fieldErrors));
            }

            copy[field] = [.. messages];
        }

        return new Error(ErrorType.Validation, ValidationCode, ValidationMessage, new ReadOnlyDictionary<string, string[]>(copy));
    }

    /// <summary>Convenience overload for a single invalid field.</summary>
    public static Error Validation(string field, string message) =>
        Validation(new Dictionary<string, string[]> { [field] = [message] });

    public override string ToString() => $"{Type}: {Code} — {Message}";

    private static string Required(string value, [System.Runtime.CompilerServices.CallerArgumentExpression(nameof(value))] string? name = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, name);
        return value;
    }
}
