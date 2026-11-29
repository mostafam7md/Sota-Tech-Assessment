namespace StudentCourses.UnitTests.Domain;

/// <summary>Fixed UTC instants with whole-microsecond precision (matches PostgreSQL timestamptz, design §3.2).</summary>
internal static class TestTime
{
    public static readonly DateTimeOffset Now = new(2026, 11, 29, 9, 30, 0, TimeSpan.Zero);

    public static readonly DateTimeOffset Later = Now.AddHours(1);

    public static readonly DateTimeOffset NonUtc = new(2026, 11, 29, 11, 30, 0, TimeSpan.FromHours(2));
}
