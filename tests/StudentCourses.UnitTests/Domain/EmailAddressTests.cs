using StudentCourses.Domain.Common;
using StudentCourses.Domain.Students;

namespace StudentCourses.UnitTests.Domain;

public sealed class EmailAddressTests
{
    [Theory]
    [InlineData("ada@example.com")]
    [InlineData("first.last+tag@sub.example.co.uk")]
    [InlineData("o'brien@example.ie")]
    [InlineData("a@b.c")]
    public void Accepts_valid_addresses(string value)
    {
        Assert.True(EmailAddress.TryCreate(value, out var email));
        Assert.Equal(value, email.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("plainaddress")]
    [InlineData("@example.com")]
    [InlineData("ada@")]
    [InlineData("ada@example")]
    [InlineData("ada@@example.com")]
    [InlineData("ada@exa@mple.com")]
    [InlineData("ada@.example.com")]
    [InlineData("ada@example.com.")]
    [InlineData("ada@example..com")]
    [InlineData("ada lovelace@example.com")]
    [InlineData("ada@exam\tple.com")]
    [InlineData("ada\u0001@example.com")]
    [InlineData("ada​@example.com")]  // zero-width space (look-alike of ada@example.com)
    [InlineData("﻿ada@example.com")]  // byte-order mark
    [InlineData("ada@exam­ple.com")]  // soft hyphen
    public void Rejects_invalid_addresses(string? value)
    {
        Assert.False(EmailAddress.TryCreate(value, out var email));
        Assert.Null(email);
        var ex = Assert.Throws<DomainValidationException>(() => EmailAddress.Create(value));
        Assert.Equal(EmailAddress.PropertyName, ex.PropertyName);
    }

    [Fact]
    public void Rejects_unpaired_surrogate()
    {
        // Built in code: xUnit v3 replaces lone surrogates in [InlineData] with U+FFFD.
        Assert.False(EmailAddress.TryCreate("ada" + '\uD800' + "@example.com", out _));
    }

    [Fact]
    public void Trims_and_normalises_to_lower_case()
    {
        var email = EmailAddress.Create("  Ada.Lovelace@Example.COM ");

        Assert.Equal("ada.lovelace@example.com", email.Value);
        Assert.Equal("ada.lovelace@example.com", email.ToString());
    }

    [Fact]
    public void Normalises_non_ascii_letters_with_invariant_culture()
    {
        Assert.Equal("élodie@exemple.fr", EmailAddress.Create("ÉLODIE@Exemple.FR").Value);
    }

    [Fact]
    public void FromTrusted_rehydrates_stored_value_without_revalidation()
    {
        var stored = EmailAddress.FromTrusted("legacy-value-without-at");

        Assert.Equal("legacy-value-without-at", stored.Value);
        Assert.Equal(EmailAddress.Create("ada@example.com"), EmailAddress.FromTrusted("ada@example.com"));
    }

    [Fact]
    public void Equality_is_case_insensitive_through_normalisation()
    {
        Assert.Equal(EmailAddress.Create("A@X.com"), EmailAddress.Create("a@x.COM"));
    }

    [Fact]
    public void Accepts_max_length_and_rejects_one_more()
    {
        var domain = "@example.com";
        var atLimit = new string('a', StudentConstraints.EmailMaxLength - domain.Length) + domain;

        Assert.True(EmailAddress.TryCreate(atLimit, out _));
        Assert.False(EmailAddress.TryCreate("a" + atLimit, out _));
    }

    [Fact]
    public void Length_limit_applies_after_trimming()
    {
        var domain = "@example.com";
        var atLimit = new string('a', StudentConstraints.EmailMaxLength - domain.Length) + domain;

        Assert.True(EmailAddress.TryCreate("  " + atLimit + "  ", out _));
    }
}
