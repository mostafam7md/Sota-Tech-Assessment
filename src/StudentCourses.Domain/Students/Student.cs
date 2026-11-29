using StudentCourses.Domain.Common;
using StudentCourses.Domain.Enrollments;

namespace StudentCourses.Domain.Students;

/// <summary>A student (SRS §5.1). State changes only through <see cref="Create"/> and <see cref="Update"/>.</summary>
public sealed class Student
{
    private readonly List<Enrollment> _enrollments = [];

    /// <summary>Required by EF Core for materialisation.</summary>
    private Student()
    {
    }

    public Guid Id { get; private set; }

    public string FirstName { get; private set; } = null!;

    public string LastName { get; private set; } = null!;

    public EmailAddress Email { get; private set; } = null!;

    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary><c>null</c> until the first <see cref="Update"/>.</summary>
    public DateTimeOffset? UpdatedAt { get; private set; }

    /// <summary>Read-only navigation mapped to a backing field; used for query projections, never mutated here.</summary>
    public IReadOnlyCollection<Enrollment> Enrollments => _enrollments.AsReadOnly();

    /// <param name="now">Current UTC time, supplied by the caller's <c>TimeProvider</c>.</param>
    public static Student Create(string firstName, string lastName, EmailAddress email, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(email);
        var createdAt = Guard.Utc(now, nameof(CreatedAt));

        var student = new Student
        {
            Id = Guid.CreateVersion7(createdAt),
            CreatedAt = createdAt,
        };
        student.SetDetails(firstName, lastName, email);

        return student;
    }

    /// <summary>Replaces the editable fields (PUT semantics, MR-06) and stamps <see cref="UpdatedAt"/>.</summary>
    public void Update(string firstName, string lastName, EmailAddress email, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(email);
        var updatedAt = Guard.Utc(now, nameof(UpdatedAt));

        SetDetails(firstName, lastName, email);
        UpdatedAt = updatedAt;
    }

    private void SetDetails(string firstName, string lastName, EmailAddress email)
    {
        // Validate everything before assigning anything, so a failed Update leaves the entity unchanged.
        var first = Guard.RequiredText(firstName, StudentConstraints.FirstNameMaxLength, nameof(FirstName));
        var last = Guard.RequiredText(lastName, StudentConstraints.LastNameMaxLength, nameof(LastName));

        FirstName = first;
        LastName = last;
        Email = email;
    }
}
