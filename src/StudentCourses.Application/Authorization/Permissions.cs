using System.Collections.ObjectModel;

namespace StudentCourses.Application.Authorization;

/// <summary>
/// Granular permissions from SRS §4.5 (FR-PA-01). Values are compared ordinally (case-sensitive) against the
/// permission claim of the validated access token; they are never taken from request bodies or headers (FR-PA-03).
/// The API registers one authorization policy per value in <see cref="All"/>, named after the permission.
/// </summary>
public static class Permissions
{
    public static class Students
    {
        public const string Read = "Students.Read";
        public const string Create = "Students.Create";
        public const string Update = "Students.Update";
        public const string Delete = "Students.Delete";
    }

    public static class Courses
    {
        public const string Read = "Courses.Read";
        public const string Create = "Courses.Create";
        public const string Update = "Courses.Update";
        public const string Delete = "Courses.Delete";
    }

    public static class Enrollments
    {
        public const string Read = "Enrollments.Read";

        /// <summary>Create and remove enrollments.</summary>
        public const string Manage = "Enrollments.Manage";
    }

    /// <summary>Every permission, in SRS table order. Read-only.</summary>
    public static IReadOnlyList<string> All { get; } = new ReadOnlyCollection<string>(
    [
        Students.Read,
        Students.Create,
        Students.Update,
        Students.Delete,
        Courses.Read,
        Courses.Create,
        Courses.Update,
        Courses.Delete,
        Enrollments.Read,
        Enrollments.Manage,
    ]);
}
