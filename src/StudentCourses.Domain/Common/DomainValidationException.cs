namespace StudentCourses.Domain.Common;

/// <summary>
/// Thrown when an entity or value object invariant is violated.
/// Requests are validated before reaching the domain, so this signals a missed validation rule
/// (defence in depth, design §2.1).
/// </summary>
public sealed class DomainValidationException : Exception
{
    public DomainValidationException(string propertyName, string message)
        : base(message)
    {
        PropertyName = propertyName;
    }

    /// <summary>Name of the domain property that failed validation, e.g. <c>FirstName</c>.</summary>
    public string PropertyName { get; }
}
