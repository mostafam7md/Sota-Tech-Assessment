namespace StudentCourses.Domain.Courses;

/// <summary>Field limits for <see cref="Course"/> (SRS §5.2, decision D-02). Reused by EF configuration and request validators.</summary>
public static class CourseConstraints
{
    public const int NameMaxLength = 200;
    public const int DescriptionMaxLength = 2000;
}
