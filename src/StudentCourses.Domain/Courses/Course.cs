using StudentCourses.Domain.Common;
using StudentCourses.Domain.Enrollments;

namespace StudentCourses.Domain.Courses;

/// <summary>A course (SRS §5.2). Names are not unique (SRS §9.7).</summary>
public sealed class Course
{
    private readonly List<Enrollment> _enrollments = [];

    /// <summary>Required by EF Core for materialisation.</summary>
    private Course()
    {
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; } = null!;

    /// <summary>Optional; blank input is stored as <c>null</c> (EC-CO-03).</summary>
    public string? Description { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary><c>null</c> until the first <see cref="Update"/>.</summary>
    public DateTimeOffset? UpdatedAt { get; private set; }

    /// <summary>Read-only navigation mapped to a backing field; used for query projections, never mutated here.</summary>
    public IReadOnlyCollection<Enrollment> Enrollments => _enrollments.AsReadOnly();

    /// <param name="now">Current UTC time, supplied by the caller's <c>TimeProvider</c>.</param>
    public static Course Create(string name, string? description, DateTimeOffset now)
    {
        var createdAt = Guard.Utc(now, nameof(CreatedAt));

        var course = new Course
        {
            Id = Guid.CreateVersion7(createdAt),
            CreatedAt = createdAt,
        };
        course.SetDetails(name, description);

        return course;
    }

    /// <summary>Replaces the editable fields (PUT semantics, MR-06) and stamps <see cref="UpdatedAt"/>.</summary>
    public void Update(string name, string? description, DateTimeOffset now)
    {
        var updatedAt = Guard.Utc(now, nameof(UpdatedAt));

        SetDetails(name, description);
        UpdatedAt = updatedAt;
    }

    private void SetDetails(string name, string? description)
    {
        // Validate everything before assigning anything, so a failed Update leaves the entity unchanged.
        var validName = Guard.RequiredText(name, CourseConstraints.NameMaxLength, nameof(Name));
        var validDescription = Guard.OptionalText(description, CourseConstraints.DescriptionMaxLength, nameof(Description));

        Name = validName;
        Description = validDescription;
    }
}
