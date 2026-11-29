using System.Diagnostics.CodeAnalysis;
using StudentCourses.Domain.Common;

namespace StudentCourses.Domain.Students;

/// <summary>
/// A student's email address. The single place where email input is trimmed, format-checked and
/// normalised to lower case (MR-03, MR-04, decision D-03). Because the stored value is normalised,
/// equality and the database unique index are case-insensitive (BR-01).
/// </summary>
public sealed record EmailAddress
{
    /// <summary>Property name reported in <see cref="DomainValidationException"/> (the student's <c>Email</c>).</summary>
    public const string PropertyName = "Email";

    private EmailAddress(string value) => Value = value;

    /// <summary>Normalised (trimmed, lower-case invariant) address.</summary>
    public string Value { get; }

    /// <summary>Creates an address or throws <see cref="DomainValidationException"/> when the input is invalid.</summary>
    public static EmailAddress Create(string? value)
    {
        return TryCreate(value, out var email)
            ? email
            : throw new DomainValidationException(PropertyName, "Email must be a valid email address of at most "
                + $"{StudentConstraints.EmailMaxLength} characters.");
    }

    /// <summary>Non-throwing variant used by request validators so the rule is defined only here.</summary>
    public static bool TryCreate(string? value, [NotNullWhen(true)] out EmailAddress? email)
    {
        email = null;
        var trimmed = value?.Trim();

        if (string.IsNullOrEmpty(trimmed)
            || trimmed.Length > StudentConstraints.EmailMaxLength
            || !HasValidFormat(trimmed))
        {
            return false;
        }

        email = new EmailAddress(trimmed.ToLowerInvariant());
        return true;
    }

    public override string ToString() => Value;

    /// <summary>
    /// Rehydrates a value already stored in the database. Used only by the EF Core value converter
    /// (Infrastructure). It skips re-validation so that a future tightening of the format rule cannot make
    /// existing rows unreadable. Every stored value was written through <see cref="Create"/>.
    /// </summary>
    internal static EmailAddress FromTrusted(string value) => new(value);

    /// <summary>
    /// MR-03 rule: exactly one '@', non-empty local part, a domain containing a '.' with no empty labels,
    /// and no whitespace, control, invisible format (e.g. U+200B, U+FEFF) or unpaired surrogate characters,
    /// so look-alike addresses cannot bypass uniqueness (BR-01). Deliberately not a full RFC 5322 parser; no DNS lookup.
    /// </summary>
    private static bool HasValidFormat(string value)
    {
        foreach (var c in value)
        {
            if (char.IsWhiteSpace(c)
                || char.IsControl(c)
                || char.IsSurrogate(c)
                || char.GetUnicodeCategory(c) == System.Globalization.UnicodeCategory.Format)
            {
                return false;
            }
        }

        var at = value.IndexOf('@', StringComparison.Ordinal);
        if (at <= 0 || at != value.LastIndexOf('@'))
        {
            return false;
        }

        var domain = value[(at + 1)..];

        return domain.Contains('.', StringComparison.Ordinal)
            && !domain.StartsWith('.')
            && !domain.EndsWith('.')
            && !domain.Contains("..", StringComparison.Ordinal);
    }
}
