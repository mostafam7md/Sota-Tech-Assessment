namespace StudentCourses.Application.Common;

/// <summary>Category of an expected failure; the API maps it to an HTTP status (design §4.1).</summary>
public enum ErrorType
{
    /// <summary>Input failed validation → 400.</summary>
    Validation,

    /// <summary>A referenced resource does not exist → 404.</summary>
    NotFound,

    /// <summary>The request conflicts with current state, e.g. duplicate email or enrollment → 409.</summary>
    Conflict,
}
