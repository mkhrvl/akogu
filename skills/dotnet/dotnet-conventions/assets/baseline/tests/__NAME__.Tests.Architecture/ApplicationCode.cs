using System.Reflection;
using System.Runtime.CompilerServices;
using ArchUnitNET.Domain.Dependencies;
using ArchUnitNET.Loader;
using Assembly = System.Reflection.Assembly;
using Type = System.Type;

namespace __NAME__.Tests.Architecture;

/// <summary>The production code the convention tests inspect. Adapt this file to the repository.</summary>
internal static class ApplicationCode
{
    public const BindingFlags Declared =
        BindingFlags.Public
        | BindingFlags.NonPublic
        | BindingFlags.Instance
        | BindingFlags.Static
        | BindingFlags.DeclaredOnly;

    /// <summary>One entry per application or module project, whose root namespace must equal its assembly name.</summary>
    public static readonly IReadOnlyList<Assembly> Assemblies = [typeof(Program).Assembly];

    private static readonly ArchUnitNET.Domain.Architecture Architecture = new ArchLoader()
        .LoadAssemblies([.. Assemblies])
        .Build();

    public static string RepositoryRoot { get; } = FindRepositoryRoot();

    public static IEnumerable<Type> Types { get; } =
        Assemblies
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => !IsGenerated(type))
            .ToList();

    public static IEnumerable<Type> TypesIn(params string[] areas) =>
        Types.Where(type =>
            areas.Any(area => IsIn(type.Namespace, type.Assembly.GetName().Name!, area))
        );

    /// <summary>Every dependency from the given areas, including those inside async methods and lambdas.</summary>
    public static IEnumerable<(string Origin, ITypeDependency Dependency)> DependenciesOf(
        params string[] areas
    ) =>
        from type in Architecture.Types
        where
            Assemblies.Any(assembly =>
                areas.Any(area => IsIn(type.Namespace.FullName, assembly.GetName().Name!, area))
            )
        from dependency in type.Dependencies
        select (type.FullName, dependency);

    public static bool IsInArea(string fullName, params string[] areas) =>
        Assemblies.Any(assembly =>
            areas.Any(area =>
                fullName.StartsWith($"{assembly.GetName().Name}.{area}.", StringComparison.Ordinal)
            )
        );

    public static bool IsGenerated(MemberInfo member) =>
        member.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false)
        || (member.DeclaringType is { } declaringType && IsGenerated(declaringType));

    /// <summary>
    /// Fails on any offender that is not exempt, and on any exemption that no longer applies. An exemption is a
    /// decision of this repository, so give it a comment with the reason or the ADR.
    /// </summary>
    public static void ShouldBeEmpty(
        IEnumerable<string> offenders,
        string because,
        params string[] exempt
    )
    {
        var found = offenders
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToList();
        var violations = found.Except(exempt).ToList();
        var stale = exempt.Except(found).ToList();

        Assert.True(violations.Count == 0, $"{because}\n  {string.Join("\n  ", violations)}");
        Assert.True(
            stale.Count == 0,
            $"Remove exemptions that no longer apply:\n  {string.Join("\n  ", stale)}"
        );
    }

    private static bool IsIn(string? @namespace, string root, string area) =>
        $"{@namespace}.".StartsWith($"{root}.{area}.", StringComparison.Ordinal);

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && directory.GetFiles("*.slnx").Length == 0)
        {
            directory = directory.Parent;
        }

        return directory?.FullName
            ?? throw new InvalidOperationException("No .slnx above the test output directory.");
    }
}
