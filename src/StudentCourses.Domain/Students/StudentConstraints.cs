namespace StudentCourses.Domain.Students;

/// <summary>Field limits for <see cref="Student"/> (SRS §5.1). Reused by EF configuration and request validators.</summary>
public static class StudentConstraints
{
    public const int FirstNameMaxLength = 100;
    public const int LastNameMaxLength = 100;
    public const int EmailMaxLength = 255;
}
