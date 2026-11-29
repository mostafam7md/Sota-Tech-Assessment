using StudentCourses.Domain.Common;
using StudentCourses.Domain.Courses;

namespace StudentCourses.UnitTests.Domain;

public sealed class CourseTests
{
    [Fact]
    public void Create_sets_fields_and_server_values()
    {
        var course = Course.Create("  Algorithms ", " Sorting and searching ", TestTime.Now);

        Assert.Equal(7, course.Id.Version);
        Assert.Equal("Algorithms", course.Name);
        Assert.Equal("Sorting and searching", course.Description);
        Assert.Equal(TestTime.Now, course.CreatedAt);
        Assert.Null(course.UpdatedAt);
    }

    [Fact]
    public void Courses_with_the_same_name_are_allowed_and_distinct()
    {
        var a = Course.Create("Algorithms", null, TestTime.Now);
        var b = Course.Create("Algorithms", null, TestTime.Now);

        Assert.NotEqual(a.Id, b.Id);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Blank_description_is_stored_as_null(string? description)
    {
        Assert.Null(Course.Create("Algorithms", description, TestTime.Now).Description);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_rejects_blank_name(string name)
    {
        var ex = Assert.Throws<DomainValidationException>(() => Course.Create(name, null, TestTime.Now));

        Assert.Equal(nameof(Course.Name), ex.PropertyName);
    }

    [Fact]
    public void Create_enforces_length_boundaries()
    {
        var maxName = new string('n', CourseConstraints.NameMaxLength);
        var maxDescription = new string('d', CourseConstraints.DescriptionMaxLength);

        var course = Course.Create(maxName, maxDescription, TestTime.Now);
        Assert.Equal(maxName, course.Name);
        Assert.Equal(maxDescription, course.Description);

        var nameEx = Assert.Throws<DomainValidationException>(() => Course.Create(maxName + "n", null, TestTime.Now));
        Assert.Equal(nameof(Course.Name), nameEx.PropertyName);

        var descEx = Assert.Throws<DomainValidationException>(() => Course.Create("Algorithms", maxDescription + "d", TestTime.Now));
        Assert.Equal(nameof(Course.Description), descEx.PropertyName);
    }

    [Fact]
    public void Create_rejects_non_utc_time()
    {
        Assert.Throws<DomainValidationException>(() => Course.Create("Algorithms", null, TestTime.NonUtc));
    }

    [Fact]
    public void Update_replaces_fields_and_stamps_updated_at()
    {
        var course = Course.Create("Algorithms", "Old", TestTime.Now);

        course.Update("Data Structures", null, TestTime.Later);

        Assert.Equal("Data Structures", course.Name);
        Assert.Null(course.Description);
        Assert.Equal(TestTime.Now, course.CreatedAt);
        Assert.Equal(TestTime.Later, course.UpdatedAt);
    }

    [Fact]
    public void Failed_update_leaves_course_unchanged()
    {
        var course = Course.Create("Algorithms", "Old", TestTime.Now);

        Assert.Throws<DomainValidationException>(() => course.Update("", "New", TestTime.Later));

        Assert.Equal("Algorithms", course.Name);
        Assert.Equal("Old", course.Description);
        Assert.Null(course.UpdatedAt);
    }

    [Fact]
    public void Update_failing_on_description_only_leaves_name_unchanged()
    {
        var course = Course.Create("Algorithms", "Old", TestTime.Now);
        var tooLong = new string('d', CourseConstraints.DescriptionMaxLength + 1);

        var ex = Assert.Throws<DomainValidationException>(() => course.Update("Data Structures", tooLong, TestTime.Later));

        Assert.Equal(nameof(Course.Description), ex.PropertyName);
        Assert.Equal("Algorithms", course.Name);
        Assert.Equal("Old", course.Description);
    }

    [Fact]
    public void Update_rejects_non_utc_time()
    {
        var course = Course.Create("Algorithms", null, TestTime.Now);

        Assert.Throws<DomainValidationException>(() => course.Update("Algorithms", null, TestTime.NonUtc));
        Assert.Null(course.UpdatedAt);
    }

    [Fact]
    public void Description_may_be_multi_line()
    {
        var course = Course.Create("Algorithms", "Week 1: sorting\nWeek 2: graphs", TestTime.Now);

        Assert.Equal("Week 1: sorting\nWeek 2: graphs", course.Description);
    }

    [Fact]
    public void Name_must_be_single_line()
    {
        Assert.Throws<DomainValidationException>(() => Course.Create("Algo\nrithms", null, TestTime.Now));
    }
}
