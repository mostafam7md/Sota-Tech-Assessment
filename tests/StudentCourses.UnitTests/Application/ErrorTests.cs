using StudentCourses.Application.Common;

namespace StudentCourses.UnitTests.Application;

public sealed class ErrorTests
{
    [Fact]
    public void NotFound_and_Conflict_have_no_field_errors()
    {
        var notFound = Error.NotFound("course.not_found", "Course was not found.");
        var conflict = Error.Conflict("student.email_taken", "Email is already in use.");

        Assert.Equal(ErrorType.NotFound, notFound.Type);
        Assert.Equal("course.not_found", notFound.Code);
        Assert.Equal("Course was not found.", notFound.Message);
        Assert.Null(notFound.FieldErrors);

        Assert.Equal(ErrorType.Conflict, conflict.Type);
        Assert.Null(conflict.FieldErrors);
    }

    [Theory]
    [InlineData(null, "message")]
    [InlineData("", "message")]
    [InlineData(" ", "message")]
    [InlineData("code", null)]
    [InlineData("code", "")]
    public void NotFound_and_Conflict_require_code_and_message(string? code, string? message)
    {
        Assert.ThrowsAny<ArgumentException>(() => Error.NotFound(code!, message!));
        Assert.ThrowsAny<ArgumentException>(() => Error.Conflict(code!, message!));
    }

    [Fact]
    public void Validation_carries_all_field_errors()
    {
        var error = Error.Validation(new Dictionary<string, string[]>
        {
            ["firstName"] = ["First name is required."],
            ["email"] = ["Email is invalid.", "Email is too long."],
        });

        Assert.Equal(ErrorType.Validation, error.Type);
        Assert.Equal(Error.ValidationCode, error.Code);
        Assert.Equal(Error.ValidationMessage, error.Message);
        Assert.NotNull(error.FieldErrors);
        Assert.Equal(2, error.FieldErrors.Count);
        Assert.Equal(["Email is invalid.", "Email is too long."], error.FieldErrors["email"]);
    }

    [Fact]
    public void Validation_single_field_overload()
    {
        var error = Error.Validation("pageSize", "Page size must be between 1 and 100.");

        Assert.Equal(["Page size must be between 1 and 100."], error.FieldErrors!["pageSize"]);
    }

    [Fact]
    public void Validation_copies_input_so_caller_changes_do_not_leak()
    {
        var messages = new[] { "original" };
        var input = new Dictionary<string, string[]> { ["name"] = messages };

        var error = Error.Validation(input);
        input["other"] = ["added later"];
        messages[0] = "mutated";

        Assert.Single(error.FieldErrors!);
        Assert.Equal("original", error.FieldErrors!["name"][0]);
    }

    [Fact]
    public void Validation_field_errors_are_read_only()
    {
        var error = Error.Validation("name", "Name is required.");

        var asDictionary = Assert.IsAssignableFrom<IDictionary<string, string[]>>(error.FieldErrors);
        Assert.Throws<NotSupportedException>(() => asDictionary["x"] = ["y"]);
    }

    [Fact]
    public void Validation_rejects_empty_or_malformed_input()
    {
        Assert.Throws<ArgumentNullException>(() => Error.Validation(null!));
        Assert.Throws<ArgumentException>(() => Error.Validation(new Dictionary<string, string[]>()));
        Assert.Throws<ArgumentException>(() => Error.Validation(new Dictionary<string, string[]> { ["name"] = [] }));
        Assert.Throws<ArgumentException>(() => Error.Validation(new Dictionary<string, string[]> { [" "] = ["msg"] }));
        Assert.Throws<ArgumentException>(() => Error.Validation(new Dictionary<string, string[]> { ["name"] = null! }));
    }
}
