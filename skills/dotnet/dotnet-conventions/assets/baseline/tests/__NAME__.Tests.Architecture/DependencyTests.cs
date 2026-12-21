using System.Text.RegularExpressions;
using ArchUnitNET.Domain.Dependencies;
using static __NAME__.Tests.Architecture.ApplicationCode;

namespace __NAME__.Tests.Architecture;

public sealed partial class DependencyTests
{
    [Fact]
    public void Each_application_or_module_has_a_Features_namespace()
    {
        Assert.NotEmpty(Assemblies);
        var covered = TypesIn("Features").Select(type => type.Assembly).ToHashSet();
        ShouldBeEmpty(
            Assemblies
                .Where(assembly => !covered.Contains(assembly))
                .Select(assembly => assembly.GetName().Name!),
            "No types under <assembly name>.Features. Check the root namespace or exempt a composition-only host."
        );
    }

    [Fact]
    public void Features_do_not_depend_on_infrastructure() =>
        ShouldBeEmpty(
            Dependencies("Features", target =>
                IsInArea(target, "Infrastructure") && !IsDbContext(target)
            ),
            "Infrastructure implements ports that Features own; only the DbContext is used directly"
        );

    [Fact]
    public void Domain_depends_on_nothing_application_or_framework_specific() =>
        ShouldBeEmpty(
            Dependencies("Domain", target =>
                IsInArea(target, "Features", "Infrastructure", "Data", "Components")
                || FrameworkRegex().IsMatch(target)
            ),
            "Domain types know no framework, mapping attribute, or clock; pass the current instant in as a parameter"
        );

    [Fact]
    public void Backend_code_does_not_depend_on_components() =>
        ShouldBeEmpty(
            from entry in DependenciesOf("Domain", "Features", "Infrastructure", "Data")
            where IsInArea(entry.Dependency.Target.FullName, "Components")
            select $"{entry.Origin} -> {entry.Dependency.Target.FullName}",
            "Components depend on Features, never the reverse"
        );

    [Fact]
    public void Components_do_not_use_a_DbContext() =>
        ShouldBeEmpty(
            Dependencies("Components", IsDbContext),
            "A circuit outlives a context; call a Feature handler, which creates one context per operation"
        );

    [Fact]
    public void Raw_SQL_stays_in_infrastructure() =>
        ShouldBeEmpty(
            from entry in DependenciesOf("Domain", "Features", "Components")
            where
                DatabaseClientRegex().IsMatch(entry.Dependency.Target.FullName)
                || (
                    entry.Dependency is MethodCallDependency call
                    && RawSqlRegex().IsMatch(call.TargetMember.FullName)
                )
            select $"{entry.Origin} -> {entry.Dependency.Target.FullName}",
            "Raw SQL and provider APIs live in Infrastructure behind a port"
        );

    [Fact]
    public void Application_code_does_not_hold_a_service_provider_or_configuration() =>
        ShouldBeEmpty(
            from type in TypesIn("Domain", "Features", "Components")
            from field in type.GetFields(Declared)
            where
                field.FieldType.FullName
                    is "System.IServiceProvider"
                        or "Microsoft.Extensions.Configuration.IConfiguration"
            select $"{type.FullName}.{field.Name}",
            "Declare the dependency in the constructor; settings arrive as IOptions<T>"
        );

    private static IEnumerable<string> Dependencies(string area, Func<string, bool> isForbidden) =>
        from entry in DependenciesOf(area)
        where isForbidden(entry.Dependency.Target.FullName)
        select $"{entry.Origin} -> {entry.Dependency.Target.FullName}";

    private static bool IsDbContext(string fullName)
    {
        for (
            var type = Types.FirstOrDefault(type => type.FullName == fullName);
            type is not null;
            type = type.BaseType
        )
        {
            if (type.FullName == "Microsoft.EntityFrameworkCore.DbContext")
            {
                return true;
            }
        }

        return false;
    }

    [GeneratedRegex(
        @"^(Microsoft\.(EntityFrameworkCore|AspNetCore)|FastEndpoints|Wolverine|System\.ComponentModel\.DataAnnotations)\.|^System\.TimeProvider$"
    )]
    private static partial Regex FrameworkRegex();

    [GeneratedRegex(
        @"^(Dapper|Microsoft\.Data\.SqlClient|Npgsql|MySqlConnector|Microsoft\.Data\.Sqlite)\."
    )]
    private static partial Regex DatabaseClientRegex();

    [GeneratedRegex(
        @"Microsoft\.EntityFrameworkCore\.\w+::(FromSql|ExecuteSql|SqlQuery|GetDbConnection)"
    )]
    private static partial Regex RawSqlRegex();
}
