namespace StudentCourses.Domain.Common;

/// <summary>Invariant checks shared by entities. All failures throw <see cref="DomainValidationException"/>.</summary>
internal static class Guard
{
    private const long TicksPerMicrosecond = TimeSpan.TicksPerMillisecond / 1000;

    /// <summary>
    /// Trims <paramref name="value"/> and requires 1..<paramref name="maxLength"/> characters of single-line,
    /// storable text (no control characters, no unpaired surrogates).
    /// </summary>
    public static string RequiredText(string? value, int maxLength, string propertyName)
    {
        var trimmed = value?.Trim();

        if (string.IsNullOrEmpty(trimmed))
        {
            throw new DomainValidationException(propertyName, $"{propertyName} is required.");
        }

        return Checked(trimmed, maxLength, allowLineBreaksAndTabs: false, propertyName);
    }

    /// <summary>
    /// Trims <paramref name="value"/>; empty or whitespace becomes <c>null</c>; otherwise at most
    /// <paramref name="maxLength"/> characters of storable text. Line breaks and tabs are allowed (multi-line text).
    /// </summary>
    public static string? OptionalText(string? value, int maxLength, string propertyName)
    {
        var trimmed = value?.Trim();

        return string.IsNullOrEmpty(trimmed)
            ? null
            : Checked(trimmed, maxLength, allowLineBreaksAndTabs: true, propertyName);
    }

    public static Guid NotEmpty(Guid value, string propertyName)
    {
        if (value == Guid.Empty)
        {
            throw new DomainValidationException(propertyName, $"{propertyName} must not be empty.");
        }

        return value;
    }

    /// <summary>
    /// Requires a UTC timestamp (offset zero; Npgsql rejects other offsets for <c>timestamptz</c>) and truncates
    /// it to whole microseconds, the precision PostgreSQL stores, so values returned before and after a database
    /// round-trip are identical.
    /// </summary>
    public static DateTimeOffset Utc(DateTimeOffset value, string propertyName)
    {
        if (value.Offset != TimeSpan.Zero)
        {
            throw new DomainValidationException(propertyName, $"{propertyName} must be in UTC.");
        }

        return new DateTimeOffset(value.Ticks - (value.Ticks % TicksPerMicrosecond), TimeSpan.Zero);
    }

    private static string Checked(string value, int maxLength, bool allowLineBreaksAndTabs, string propertyName)
    {
        if (value.Length > maxLength)
        {
            throw new DomainValidationException(propertyName, $"{propertyName} must be at most {maxLength} characters.");
        }

        for (var i = 0; i < value.Length; i++)
        {
            var c = value[i];

            if (char.IsControl(c) && !(allowLineBreaksAndTabs && c is '\r' or '\n' or '\t'))
            {
                // Includes '\0', which PostgreSQL text columns reject (SQLSTATE 22021).
                throw new DomainValidationException(propertyName, $"{propertyName} contains invalid characters.");
            }

            if (char.IsHighSurrogate(c) && i + 1 < value.Length && char.IsLowSurrogate(value[i + 1]))
            {
                i++; // valid surrogate pair (e.g. emoji, supplementary-plane letters)
            }
            else if (char.IsSurrogate(c))
            {
                // Unpaired surrogate: not encodable as UTF-8, Npgsql would throw on write.
                throw new DomainValidationException(propertyName, $"{propertyName} contains invalid characters.");
            }
        }

        return value;
    }
}
