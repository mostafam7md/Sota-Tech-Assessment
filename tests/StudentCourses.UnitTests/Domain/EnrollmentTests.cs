using StudentCourses.Domain.Common;
using StudentCourses.Domain.Courses;
using StudentCourses.Domain.Enrollments;
using StudentCourses.Domain.Students;

namespace StudentCourses.UnitTests.Domain;

public sealed class EnrollmentTests
{
    private static readonly Guid StudentId = Guid.CreateVersion7();
    private static readonly Guid CourseId = Guid.CreateVersion7();

    [Fact]
    public void Create_sets_fields()
    {
        var enrollment = Enrollment.Create(StudentId, CourseId, TestTime.Now);

        Assert.Equal(7, enrollment.Id.Version);
        Assert.Equal(StudentId, enrollment.StudentId);
        Assert.Equal(CourseId, enrollment.CourseId);
        Assert.Equal(TestTime.Now, enrollment.EnrolledAt);
    }

    [Fact]
    public void Re_enrolling_creates_a_new_enrollment_with_new_time()
    {
        var first = Enrollment.Create(StudentId, CourseId, TestTime.Now);
        var second = Enrollment.Create(StudentId, CourseId, TestTime.Later);

        Assert.NotEqual(first.Id, second.Id);
        Assert.Equal(TestTime.Later, second.EnrolledAt);
    }

    [Fact]
    public void Create_rejects_empty_ids()
    {
        var studentEx = Assert.Throws<DomainValidationException>(() => Enrollment.Create(Guid.Empty, CourseId, TestTime.Now));
        Assert.Equal(nameof(Enrollment.StudentId), studentEx.PropertyName);

        var courseEx = Assert.Throws<DomainValidationException>(() => Enrollment.Create(StudentId, Guid.Empty, TestTime.Now));
        Assert.Equal(nameof(Enrollment.CourseId), courseEx.PropertyName);
    }

    [Fact]
    public void Create_rejects_non_utc_time()
    {
        var ex = Assert.Throws<DomainValidationException>(() => Enrollment.Create(StudentId, CourseId, TestTime.NonUtc));

        Assert.Equal(nameof(Enrollment.EnrolledAt), ex.PropertyName);
    }

    [Fact]
    public void New_students_and_courses_start_with_no_enrollments()
    {
        Assert.Empty(Student.Create("Ada", "Lovelace", EmailAddress.Create("ada@example.com"), TestTime.Now).Enrollments);
        Assert.Empty(Course.Create("Algorithms", null, TestTime.Now).Enrollments);
    }

    [Fact]
    public void Enrollment_collections_cannot_be_mutated_by_callers()
    {
        var student = Student.Create("Ada", "Lovelace", EmailAddress.Create("ada@example.com"), TestTime.Now);

        var asCollection = Assert.IsAssignableFrom<ICollection<Enrollment>>(student.Enrollments);
        Assert.True(asCollection.IsReadOnly);
        Assert.Throws<NotSupportedException>(() => asCollection.Add(Enrollment.Create(StudentId, CourseId, TestTime.Now)));
    }
}
