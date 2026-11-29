using StudentCourses.Domain.Common;
using StudentCourses.Domain.Courses;
using StudentCourses.Domain.Students;

namespace StudentCourses.Domain.Enrollments;

/// <summary>
/// Explicit junction entity between <see cref="Students.Student"/> and <see cref="Courses.Course"/> (SRS §5.3–5.4).
/// Created on its own rather than through <c>Student.Enroll(...)</c> so adding one enrollment does not require
/// loading all of a student's enrollments (design §2.2). Uniqueness of (StudentId, CourseId) is enforced by the
/// application pre-check and the database unique index, not here.
/// </summary>
public sealed class Enrollment
{
    /// <summary>Required by EF Core for materialisation.</summary>
    private Enrollment()
    {
    }

    /// <summary>Surrogate primary key (SRS §5.3).</summary>
    public Guid Id { get; private set; }

    public Guid StudentId { get; private set; }

    public Guid CourseId { get; private set; }

    public DateTimeOffset EnrolledAt { get; private set; }

    /// <summary>Navigation populated by EF Core when loaded; used only for query projections.</summary>
    public Student Student { get; private set; } = null!;

    /// <summary>Navigation populated by EF Core when loaded; used only for query projections.</summary>
    public Course Course { get; private set; } = null!;

    /// <param name="now">Current UTC time, supplied by the caller's <c>TimeProvider</c>.</param>
    public static Enrollment Create(Guid studentId, Guid courseId, DateTimeOffset now)
    {
        var enrolledAt = Guard.Utc(now, nameof(EnrolledAt));

        return new Enrollment
        {
            Id = Guid.CreateVersion7(enrolledAt),
            StudentId = Guard.NotEmpty(studentId, nameof(StudentId)),
            CourseId = Guard.NotEmpty(courseId, nameof(CourseId)),
            EnrolledAt = enrolledAt,
        };
    }
}
