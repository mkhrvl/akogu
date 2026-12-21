using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using static __NAME__.Tests.Architecture.ApplicationCode;

namespace __NAME__.Tests.Architecture;

/// <summary>Rules that the compiled assembly cannot show.</summary>
public sealed partial class SourceTests
{
    // The first major version that needs a commercial license, or 0 for a package that is never used.
    private static readonly Dictionary<string, int> RejectedFrom = new(
        StringComparer.OrdinalIgnoreCase
    )
    {
        ["AutoMapper"] = 15,
        ["FluentAssertions"] = 8,
        ["MassTransit"] = 9,
        ["MediatR"] = 13,
        ["Microsoft.EntityFrameworkCore.InMemory"] = 0,
    };

    [Fact]
    public void Packages_suit_commercial_work_and_relational_tests() =>
        ShouldBeEmpty(
            from package in XDocument
                .Load(Path.Combine(RepositoryRoot, "Directory.Packages.props"))
                .Descendants("PackageVersion")
            let id = package.Attribute("Include")?.Value
            let version = package.Attribute("Version")?.Value
            where
                id is not null
                && version is not null
                && RejectedFrom.TryGetValue(id, out var major)
                && int.Parse(version.TrimStart('[').Split('.')[0], CultureInfo.InvariantCulture)
                    >= major
            select $"{id} {version}",
            "Use AwesomeAssertions, hand-written mapping, direct handler injection, Wolverine, or Testcontainers"
        );

    [Fact]
    public void Every_project_is_in_the_solution()
    {
        var solution = File.ReadAllText(Directory.GetFiles(RepositoryRoot, "*.slnx").Single())
            .Replace('\\', '/');
        ShouldBeEmpty(
            FilesIn("src", "*.csproj")
                .Concat(FilesIn("tests", "*.csproj"))
                .Where(project => !solution.Contains(project)),
            "verify.sh builds only what the solution holds"
        );
    }

    [Fact]
    public void Bound_options_are_validated_on_start() =>
        ShouldBeEmpty(
            from file in FilesIn("src", "*.cs")
            from Match registration in OptionsRegistrationRegex().Matches(Read(file))
            where
                registration.Value.Contains(".Bind", StringComparison.Ordinal)
                && !registration.Value.Contains(".ValidateOnStart(", StringComparison.Ordinal)
            select file,
            "Use AddOptionsWithValidateOnStart<T>().BindConfiguration(...).ValidateDataAnnotations()"
        );

    [Fact]
    public void Components_declare_dependencies_in_the_code_behind() =>
        ShouldBeEmpty(
            FilesIn("src", "*.razor").Where(file => InjectDirectiveRegex().IsMatch(Read(file))),
            "Declare [Inject] private IFoo Foo { get; set; } = null!; in the .razor.cs partial class"
        );

    private static string Read(string file) => File.ReadAllText(Path.Combine(RepositoryRoot, file));

    private static IEnumerable<string> FilesIn(string folder, string searchPattern)
    {
        var root = Path.Combine(RepositoryRoot, folder);
        return Directory.Exists(root)
            ? Directory
                .EnumerateFiles(root, searchPattern, SearchOption.AllDirectories)
                .Select(file => Path.GetRelativePath(RepositoryRoot, file).Replace('\\', '/'))
                .Where(file => !BuildOutputRegex().IsMatch(file))
            : [];
    }

    [GeneratedRegex(@"\.AddOptions<[^;]*;")]
    private static partial Regex OptionsRegistrationRegex();

    [GeneratedRegex(@"^@inject\b", RegexOptions.Multiline)]
    private static partial Regex InjectDirectiveRegex();

    [GeneratedRegex("/(bin|obj)/")]
    private static partial Regex BuildOutputRegex();
}
