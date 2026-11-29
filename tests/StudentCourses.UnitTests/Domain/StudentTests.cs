using StudentCourses.Domain.Common;
using StudentCourses.Domain.Students;

namespace StudentCourses.UnitTests.Domain;

public sealed class StudentTests
{
    private static readonly EmailAddress Email = EmailAddress.Create("ada@example.com");

    [Fact]
    public void Create_sets_fields_and_server_values()
    {
        var student = Student.Create("  Ada ", " Lovelace ", Email, TestTime.Now);

        Assert.NotEqual(Guid.Empty, student.Id);
        Assert.Equal(7, student.Id.Version);
        Assert.Equal("Ada", student.FirstName);
        Assert.Equal("Lovelace", student.LastName);
        Assert.Equal(Email, student.Email);
        Assert.Equal(TestTime.Now, student.CreatedAt);
        Assert.Null(student.UpdatedAt);
    }

    [Fact]
    public void Create_generates_distinct_ids()
    {
        var a = Student.Create("Ada", "Lovelace", Email, TestTime.Now);
        var b = Student.Create("Ada", "Lovelace", Email, TestTime.Now);

        Assert.NotEqual(a.Id, b.Id);
    }

    [Fact]
    public void Id_is_uuid_v7_carrying_the_creation_time()
    {
        var student = Student.Create("Ada", "Lovelace", Email, TestTime.Now);

        // UUID v7: first 48 bits are Unix milliseconds (RFC 9562).
        var bytes = student.Id.ToByteArray(bigEndian: true);
        var unixMs = ((long)bytes[0] << 40) | ((long)bytes[1] << 32) | ((long)bytes[2] << 24)
            | ((long)bytes[3] << 16) | ((long)bytes[4] << 8) | bytes[5];

        Assert.Equal(TestTime.Now.ToUnixTimeMilliseconds(), unixMs);
    }

    [Fact]
    public void Timestamps_are_truncated_to_microseconds()
    {
        var precise = TestTime.Now.AddTicks(5);
        var student = Student.Create("Ada", "Lovelace", Email, precise);

        Assert.Equal(TestTime.Now, student.CreatedAt);

        student.Update("Ada", "Lovelace", Email, TestTime.Later.AddTicks(9));
        Assert.Equal(TestTime.Later, student.UpdatedAt);
    }

    [Theory]
    [InlineData(null, "Lovelace", nameof(Student.FirstName))]
    [InlineData("Ada", null, nameof(Student.LastName))]
    [InlineData("Ada\0", "Lovelace", nameof(Student.FirstName))]
    [InlineData("Ada", "Love\nlace", nameof(Student.LastName))]
    public void Create_rejects_null_and_unstorable_names(string? first, string? last, string property)
    {
        var ex = Assert.Throws<DomainValidationException>(() => Student.Create(first!, last!, Email, TestTime.Now));

        Assert.Equal(property, ex.PropertyName);
    }

    [Fact]
    public void Update_rejects_null_email_without_changing_state()
    {
        var student = Student.Create("Ada", "Lovelace", Email, TestTime.Now);

        Assert.Throws<ArgumentNullException>(() => student.Update("Ada", "Lovelace", null!, TestTime.Later));
        Assert.Equal(Email, student.Email);
        Assert.Null(student.UpdatedAt);
    }

    [Theory]
    [InlineData("", "Lovelace", nameof(Student.FirstName))]
    [InlineData("   ", "Lovelace", nameof(Student.FirstName))]
    [InlineData("Ada", "", nameof(Student.LastName))]
    [InlineData("Ada", " ", nameof(Student.LastName))]
    public void Create_rejects_blank_names(string first, string last, string property)
    {
        var ex = Assert.Throws<DomainValidationException>(() => Student.Create(first, last, Email, TestTime.Now));

        Assert.Equal(property, ex.PropertyName);
    }

    [Fact]
    public void Create_enforces_name_length_boundaries()
    {
        var max = new string('a', StudentConstraints.FirstNameMaxLength);

        Assert.Equal(max, Student.Create(max, max, Email, TestTime.Now).FirstName);
        Assert.Throws<DomainValidationException>(() => Student.Create(max + "a", "Lovelace", Email, TestTime.Now));
        Assert.Throws<DomainValidationException>(() => Student.Create("Ada", max + "a", Email, TestTime.Now));
    }

    [Theory]
    [InlineData("José", "Müller")]
    [InlineData("Seán", "O'Brien")]
    [InlineData("Mary-Jane", "Smith-Jones")]
    public void Create_accepts_unicode_apostrophes_and_hyphens(string first, string last)
    {
        var student = Student.Create(first, last, Email, TestTime.Now);

        Assert.Equal(first, student.FirstName);
        Assert.Equal(last, student.LastName);
    }

    [Fact]
    public void Create_rejects_null_email_and_non_utc_time()
    {
        Assert.Throws<ArgumentNullException>(() => Student.Create("Ada", "Lovelace", null!, TestTime.Now));
        Assert.Throws<DomainValidationException>(() => Student.Create("Ada", "Lovelace", Email, TestTime.NonUtc));
    }

    [Fact]
    public void Update_replaces_fields_and_stamps_updated_at()
    {
        var student = Student.Create("Ada", "Lovelace", Email, TestTime.Now);
        var newEmail = EmailAddress.Create("countess@example.com");

        student.Update(" Augusta ", "King", newEmail, TestTime.Later);

        Assert.Equal("Augusta", student.FirstName);
        Assert.Equal("King", student.LastName);
        Assert.Equal(newEmail, student.Email);
        Assert.Equal(TestTime.Now, student.CreatedAt);
        Assert.Equal(TestTime.Later, student.UpdatedAt);
    }

    [Fact]
    public void Failed_update_leaves_student_unchanged()
    {
        var student = Student.Create("Ada", "Lovelace", Email, TestTime.Now);

        Assert.Throws<DomainValidationException>(
            () => student.Update("Augusta", "  ", EmailAddress.Create("x@example.com"), TestTime.Later));

        Assert.Equal("Ada", student.FirstName);
        Assert.Equal("Lovelace", student.LastName);
        Assert.Equal(Email, student.Email);
        Assert.Null(student.UpdatedAt);
    }

    [Fact]
    public void Update_rejects_non_utc_time()
    {
        var student = Student.Create("Ada", "Lovelace", Email, TestTime.Now);

        Assert.Throws<DomainValidationException>(() => student.Update("Ada", "Lovelace", Email, TestTime.NonUtc));
        Assert.Null(student.UpdatedAt);
    }
}
