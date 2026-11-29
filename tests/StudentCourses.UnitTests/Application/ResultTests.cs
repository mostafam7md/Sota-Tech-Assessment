using StudentCourses.Application.Common;

namespace StudentCourses.UnitTests.Application;

public sealed class ResultTests
{
    private static readonly Error NotFound = Error.NotFound("student.not_found", "Student was not found.");

    [Fact]
    public void Success_has_no_error()
    {
        var result = Result.Success();

        Assert.True(result.IsSuccess);
        Assert.False(result.IsFailure);
        Assert.Null(result.Error);
    }

    [Fact]
    public void Failure_carries_its_error()
    {
        var result = Result.Failure(NotFound);

        Assert.False(result.IsSuccess);
        Assert.True(result.IsFailure);
        Assert.Same(NotFound, result.Error);
    }

    [Fact]
    public void Failure_requires_an_error()
    {
        Assert.Throws<ArgumentNullException>(() => Result.Failure(null!));
        Assert.Throws<ArgumentNullException>(() => Result<string>.Failure(null!));
    }

    [Fact]
    public void Generic_success_exposes_value_and_no_error()
    {
        var result = Result.Success("value");

        Assert.True(result.IsSuccess);
        Assert.Null(result.Error);
        Assert.Equal("value", result.Value);
    }

    [Fact]
    public void Generic_success_rejects_null_value()
    {
        Assert.Throws<ArgumentNullException>(() => Result.Success<string>(null!));
    }

    [Fact]
    public void Generic_failure_has_no_value()
    {
        var result = Result.Failure<string>(NotFound);

        Assert.True(result.IsFailure);
        Assert.Same(NotFound, result.Error);
        var ex = Assert.Throws<InvalidOperationException>(() => result.Value);
        Assert.Contains("student.not_found", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Value_types_are_supported()
    {
        Result<int> zero = 0;

        Assert.True(zero.IsSuccess);
        Assert.Equal(0, zero.Value);
    }

    [Fact]
    public void Implicit_conversions_create_success_and_failure()
    {
        Result<string> fromValue = "value";
        Result<string> fromError = NotFound;
        Result plainFromError = NotFound;

        Assert.True(fromValue.IsSuccess);
        Assert.True(fromError.IsFailure);
        Assert.True(plainFromError.IsFailure);
    }

    [Fact]
    public void Generic_result_is_usable_as_plain_result()
    {
        Result result = Result.Failure<int>(NotFound);

        Assert.Same(NotFound, result.Error);
    }
}
