using StudentCourses.Domain.Common;

namespace StudentCourses.UnitTests.Domain;

public sealed class GuardTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n")]
    public void RequiredText_rejects_missing_or_blank(string? value)
    {
        var ex = Assert.Throws<DomainValidationException>(() => Guard.RequiredText(value, 10, "Name"));

        Assert.Equal("Name", ex.PropertyName);
    }

    [Fact]
    public void RequiredText_trims_value()
    {
        Assert.Equal("Ada", Guard.RequiredText("  Ada  ", 10, "Name"));
    }

    [Fact]
    public void RequiredText_accepts_exact_max_length_after_trimming()
    {
        var value = " " + new string('a', 10) + " ";

        Assert.Equal(10, Guard.RequiredText(value, 10, "Name").Length);
    }

    [Fact]
    public void RequiredText_rejects_over_max_length()
    {
        Assert.Throws<DomainValidationException>(() => Guard.RequiredText(new string('a', 11), 10, "Name"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void OptionalText_normalises_blank_to_null(string? value)
    {
        Assert.Null(Guard.OptionalText(value, 10, "Description"));
    }

    [Fact]
    public void OptionalText_trims_and_enforces_max_length()
    {
        Assert.Equal("text", Guard.OptionalText(" text ", 10, "Description"));
        Assert.Throws<DomainValidationException>(() => Guard.OptionalText(new string('a', 11), 10, "Description"));
    }

    [Fact]
    public void NotEmpty_rejects_empty_guid()
    {
        Assert.Throws<DomainValidationException>(() => Guard.NotEmpty(Guid.Empty, "StudentId"));

        var id = Guid.NewGuid();
        Assert.Equal(id, Guard.NotEmpty(id, "StudentId"));
    }

    [Fact]
    public void Utc_rejects_non_zero_offset()
    {
        var local = new DateTimeOffset(2026, 1, 1, 10, 0, 0, TimeSpan.FromHours(2));

        Assert.Throws<DomainValidationException>(() => Guard.Utc(local, "CreatedAt"));
        Assert.Equal(local.ToUniversalTime(), Guard.Utc(local.ToUniversalTime(), "CreatedAt"));
    }

    [Fact]
    public void Utc_truncates_to_whole_microseconds()
    {
        var precise = new DateTimeOffset(2026, 1, 1, 10, 0, 0, TimeSpan.Zero).AddTicks(1_234_567); // 123456.7 µs

        var result = Guard.Utc(precise, "CreatedAt");

        Assert.Equal(precise.AddTicks(-7), result);
        Assert.Equal(TimeSpan.Zero, result.Offset);
    }

    [Theory]
    [InlineData("Ada\0")]
    [InlineData("A\u0001da")]
    [InlineData("Ada\u007F")]
    [InlineData("A\nda")]
    [InlineData("A\tda")]
    public void RequiredText_rejects_unstorable_or_control_characters(string value)
    {
        var ex = Assert.Throws<DomainValidationException>(() => Guard.RequiredText(value, 50, "Name"));

        Assert.Equal("Name", ex.PropertyName);
    }

    // Unpaired surrogates are built in code: xUnit v3 serialises [InlineData] strings and replaces lone
    // surrogates with U+FFFD, so as theory data they would never reach the code under test.
    public static readonly string[] UnpairedSurrogates =
    [
        "Ada" + '\uD800',           // unpaired high surrogate at end
        '\uDC00' + "Ada",           // unpaired low surrogate at start
        "A" + '\uDC00' + '\uD800' + "da", // reversed pair
        "A" + '\uD800' + "da",      // high surrogate followed by a non-surrogate
    ];

    [Fact]
    public void RequiredText_rejects_unpaired_surrogates()
    {
        foreach (var value in UnpairedSurrogates)
        {
            var ex = Assert.Throws<DomainValidationException>(() => Guard.RequiredText(value, 50, "Name"));
            Assert.Equal("Name", ex.PropertyName);
        }
    }

    [Fact]
    public void Text_accepts_valid_surrogate_pairs()
    {
        Assert.Equal("Ada 😀", Guard.RequiredText("Ada 😀", 50, "Name"));
        Assert.Equal("𝒜da", Guard.OptionalText("𝒜da", 50, "Description"));
    }

    [Fact]
    public void OptionalText_allows_line_breaks_and_tabs_but_not_other_controls()
    {
        Assert.Equal("Line 1\r\nLine 2\tend", Guard.OptionalText("Line 1\r\nLine 2\tend", 50, "Description"));
        Assert.Throws<DomainValidationException>(() => Guard.OptionalText("Line\0", 50, "Description"));
        Assert.Throws<DomainValidationException>(() => Guard.OptionalText("Bad" + '\uD800', 50, "Description"));
    }
}
