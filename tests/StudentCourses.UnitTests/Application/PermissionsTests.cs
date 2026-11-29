using System.Reflection;
using StudentCourses.Application.Authorization;

namespace StudentCourses.UnitTests.Application;

public sealed class PermissionsTests
{
    /// <summary>Copied verbatim from the SRS §4.5 FR-PA-01 table.</summary>
    private static readonly string[] SrsPermissions =
    [
        "Students.Read",
        "Students.Create",
        "Students.Update",
        "Students.Delete",
        "Courses.Read",
        "Courses.Create",
        "Courses.Update",
        "Courses.Delete",
        "Enrollments.Read",
        "Enrollments.Manage",
    ];

    [Fact]
    public void All_matches_the_srs_table_exactly()
    {
        // Assert.Equal on sequences compares with ordinal string equality, so casing must match too.
        Assert.Equal(SrsPermissions, Permissions.All);
    }

    [Fact]
    public void All_has_no_duplicates()
    {
        Assert.Equal(Permissions.All.Count, Permissions.All.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void Every_declared_constant_is_listed_in_All()
    {
        var declared = typeof(Permissions)
            .GetNestedTypes()
            .SelectMany(type => type.GetFields(BindingFlags.Public | BindingFlags.Static))
            .Where(field => field.IsLiteral)
            .Select(field => (string)field.GetRawConstantValue()!)
            .Order(StringComparer.Ordinal);

        Assert.Equal(Permissions.All.Order(StringComparer.Ordinal), declared);
    }

    [Fact]
    public void All_cannot_be_modified_by_callers()
    {
        var asList = Assert.IsAssignableFrom<IList<string>>(Permissions.All);

        Assert.True(asList.IsReadOnly);
        Assert.Throws<NotSupportedException>(() => asList[0] = "Students.Admin");
    }
}
