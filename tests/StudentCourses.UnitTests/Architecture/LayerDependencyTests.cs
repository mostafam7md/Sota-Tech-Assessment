using System.Reflection;

namespace StudentCourses.UnitTests.Architecture;

/// <summary>
/// Enforces the dependency rules of design §1.1 (NFR-08) on the compiled assemblies.
/// <see cref="Assembly.GetReferencedAssemblies"/> lists only assemblies whose types the layer actually uses,
/// so a forbidden dependency fails this test as soon as code starts using it.
/// </summary>
public sealed class LayerDependencyTests
{
    private const string Domain = "StudentCourses.Domain";
    private const string Application = "StudentCourses.Application";
    private const string Infrastructure = "StudentCourses.Infrastructure";
    private const string Api = "StudentCourses.Api";

    private static readonly string[] Frameworks =
    [
        "Microsoft.EntityFrameworkCore",
        "Microsoft.AspNetCore",
        "Npgsql",
    ];

    public static TheoryData<string, string[]> Rules => new()
    {
        // Domain: no project, persistence or web dependencies at all.
        { Domain, [Application, Infrastructure, Api, .. Frameworks] },

        // Application: Domain (+ FluentValidation) only; no EF Core, ASP.NET Core or Npgsql.
        { Application, [Infrastructure, Api, .. Frameworks] },

        // Infrastructure: implements Application ports; must not depend on the web layer.
        { Infrastructure, [Api, "Microsoft.AspNetCore"] },
    };

    [Theory]
    [MemberData(nameof(Rules))]
    public void Layer_does_not_reference_forbidden_assemblies(string layer, string[] forbiddenPrefixes)
    {
        var violations = Assembly.Load(layer)
            .GetReferencedAssemblies()
            .Select(reference => reference.Name!)
            .Where(name => forbiddenPrefixes.Any(prefix => IsSameOrChild(name, prefix)))
            .Order(StringComparer.Ordinal)
            .ToArray();

        Assert.True(violations.Length == 0, $"{layer} must not reference: {string.Join(", ", violations)}");
    }

    [Fact]
    public void Application_references_no_project_other_than_domain()
    {
        var projectReferences = Assembly.Load(Application)
            .GetReferencedAssemblies()
            .Select(reference => reference.Name!)
            .Where(name => IsSameOrChild(name, "StudentCourses"));

        Assert.All(projectReferences, name => Assert.Equal(Domain, name));
    }

    /// <summary>Matches <c>Npgsql</c> and <c>Npgsql.EntityFrameworkCore.PostgreSQL</c>, but not <c>NpgsqlFoo</c>.</summary>
    private static bool IsSameOrChild(string name, string prefix) =>
        name.Equals(prefix, StringComparison.Ordinal)
        || name.StartsWith(prefix + ".", StringComparison.Ordinal);
}
