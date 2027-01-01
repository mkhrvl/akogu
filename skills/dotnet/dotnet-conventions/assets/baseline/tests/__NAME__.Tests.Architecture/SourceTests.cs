using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using static __NAME__.Tests.Architecture.ApplicationCode;

namespace __NAME__.Tests.Architecture;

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
    public void Inline_AddOptions_bindings_validate_on_start() =>
        ShouldBeEmpty(
            from file in SourceFiles("src")
            from call in Parse(file).DescendantNodes().OfType<InvocationExpressionSyntax>()
            where
                call.Expression
                    is MemberAccessExpressionSyntax
                    {
                        Name: GenericNameSyntax { Identifier.ValueText: "AddOptions" }
                    }
            let chain = ChainedMethods(call).ToArray()
            where
                chain.Any(name => name is "Bind" or "BindConfiguration")
                && !chain.Contains("ValidateOnStart")
            select file,
            "Use AddOptionsWithValidateOnStart<T>().BindConfiguration(...).ValidateDataAnnotations()"
        );

    [Fact]
    public void Endpoints_log_through_the_built_in_Logger() =>
        ShouldBeEmpty(
            from file in SourceFiles("src")
            from type in Parse(file).DescendantNodes().OfType<ClassDeclarationSyntax>()
            where IsFastEndpoint(type) && DeclaresLogger(type)
            select $"{file}: {type.Identifier.ValueText}",
            "Use the endpoint's Logger property, which logs under the endpoint type's category"
        );

    private static bool IsFastEndpoint(ClassDeclarationSyntax type) =>
        type.BaseList?.Types.Any(baseType => EndpointBaseRegex().IsMatch(baseType.Type.ToString())) == true;

    private static bool DeclaresLogger(ClassDeclarationSyntax type) =>
        type
            .Members.OfType<ConstructorDeclarationSyntax>()
            .SelectMany(constructor => constructor.ParameterList.Parameters)
            .Concat(type.ParameterList?.Parameters ?? [])
            .Select(parameter => parameter.Type)
            .Concat(type.Members.OfType<PropertyDeclarationSyntax>().Select(property => property.Type))
            .OfType<TypeSyntax>()
            .SelectMany(declared => declared.DescendantTokens())
            .Any(token => token.ValueText is "ILogger" or "ILoggerFactory");

    [Fact]
    public void Single_top_level_types_match_their_file_names() =>
        ShouldBeEmpty(
            from file in SourceFiles("src")
            let root = Parse(file)
            where !root.Members.OfType<GlobalStatementSyntax>().Any()
            let types = root.DescendantNodes()
                .OfType<BaseTypeDeclarationSyntax>()
                .Where(type =>
                    type.Parent is CompilationUnitSyntax or BaseNamespaceDeclarationSyntax
                )
                .ToArray()
            where
                types is [var type]
                && !type.Modifiers.Any(token => token.IsKind(SyntaxKind.PartialKeyword))
                && !MatchesFileName(file, type)
            select file,
            "Name the file after its top-level type"
        );

    private static bool MatchesFileName(string file, BaseTypeDeclarationSyntax type)
    {
        var name = type.Identifier.ValueText;
        var stem = Path.GetFileNameWithoutExtension(file);
        if (stem == name)
            return true;

        // EF Core prefixes migration files with a timestamp, including hand-written migrations.
        if (
            type is not ClassDeclarationSyntax
            || MigrationTimestampRegex().Replace(stem, string.Empty) != name
        )
            return false;

        var namespaces = type.Ancestors()
            .OfType<BaseNamespaceDeclarationSyntax>()
            .Reverse()
            .SelectMany(ns =>
                ns.Name.DescendantTokens().Where(token => token.IsKind(SyntaxKind.IdentifierToken))
            )
            .Select(token => token.ValueText);
        var fullName = string.Join(".", namespaces.Append(name));
        return Types.Any(candidate =>
            candidate.FullName == fullName
            && candidate.BaseType?.FullName == "Microsoft.EntityFrameworkCore.Migrations.Migration"
        );
    }

    [Fact]
    public void Members_follow_declaration_order() =>
        ShouldBeEmpty(
            from file in SourceFiles("src")
            from type in Parse(file).DescendantNodes().OfType<TypeDeclarationSyntax>()
            where type is not RecordDeclarationSyntax { ParameterList: not null }
            where HasMisplacedMember(type)
            select $"{file}: {type.Identifier.ValueText}",
            "Order fields, properties/indexers/events, constructors, methods, then nested types. Put public/protected methods before private helpers. Preserve initializer dependencies. Positional records are exempt."
        );

    private static bool HasMisplacedMember(TypeDeclarationSyntax type)
    {
        var previous = 0;
        var sawPrivateMethod = false;
        foreach (var member in type.Members)
        {
            var group = member switch
            {
                FieldDeclarationSyntax => 1,
                BasePropertyDeclarationSyntax or EventFieldDeclarationSyntax => 2,
                ConstructorDeclarationSyntax => 3,
                BaseMethodDeclarationSyntax => 4,
                BaseTypeDeclarationSyntax or DelegateDeclarationSyntax => 5,
                _ => previous,
            };
            if (group < previous)
                return true;

            previous = group;
            if (member is not MethodDeclarationSyntax method)
                continue;

            var modifiers = method.Modifiers;
            if (
                sawPrivateMethod
                && (
                    modifiers.Any(SyntaxKind.PublicKeyword)
                    || modifiers.Any(SyntaxKind.ProtectedKeyword)
                )
            )
                return true;

            sawPrivateMethod |=
                modifiers.Any(SyntaxKind.PrivateKeyword)
                && !modifiers.Any(SyntaxKind.ProtectedKeyword);
        }

        return false;
    }

    [Fact]
    public void Empty_strings_are_written_as_string_Empty() =>
        ShouldBeEmpty(
            from file in SourceFiles("src").Concat(SourceFiles("tests"))
            where !MigrationTimestampRegex().IsMatch(Path.GetFileName(file))
            from literal in Parse(file).DescendantNodes().OfType<LiteralExpressionSyntax>()
            where
                literal.IsKind(SyntaxKind.StringLiteralExpression)
                && literal.Token.ValueText.Length == 0
                && !NeedsConstant(literal)
            select $"{file}:{literal.GetLocation().GetLineSpan().StartLinePosition.Line + 1}",
            "Use string.Empty. Constants, patterns, attributes, and default parameters keep the literal."
        );

    private static bool NeedsConstant(LiteralExpressionSyntax literal) =>
        literal
            .Ancestors()
            .Any(ancestor =>
                ancestor switch
                {
                    AttributeSyntax
                    or ParameterSyntax
                    or ConstantPatternSyntax
                    or CaseSwitchLabelSyntax => true,
                    FieldDeclarationSyntax field => field.Modifiers.Any(SyntaxKind.ConstKeyword),
                    LocalDeclarationStatementSyntax local => local.IsConst,
                    _ => false,
                }
            );

    [Fact]
    public void Fact_and_Theory_classes_end_with_Tests() =>
        ShouldBeEmpty(
            from file in SourceFiles("tests")
            from type in Parse(file).DescendantNodes().OfType<ClassDeclarationSyntax>()
            where
                !type.Identifier.ValueText.EndsWith("Tests", StringComparison.Ordinal)
                && type.Members.OfType<MethodDeclarationSyntax>()
                    .SelectMany(method => method.AttributeLists)
                    .SelectMany(list => list.Attributes)
                    .Any(attribute =>
                        attribute.Name.GetLastToken().ValueText
                            is "Fact"
                                or "Theory"
                                or "FactAttribute"
                                or "TheoryAttribute"
                    )
            select file,
            "Name the test class after the subject with a Tests suffix"
        );

    [Fact]
    public void Components_declare_dependencies_in_the_code_behind() =>
        ShouldBeEmpty(
            FilesIn("src", "*.razor").Where(file => InjectDirectiveRegex().IsMatch(Read(file))),
            "Declare [Inject] private IFoo Foo { get; set; } = null!; in the .razor.cs partial class"
        );

    private static IEnumerable<string> SourceFiles(string folder) =>
        FilesIn(folder, "*.cs").Where(file => !GeneratedFileRegex().IsMatch(file));

    private static CompilationUnitSyntax Parse(string file) =>
        CSharpSyntaxTree.ParseText(Read(file)).GetCompilationUnitRoot();

    private static IEnumerable<string> ChainedMethods(InvocationExpressionSyntax call)
    {
        while (
            call.Parent
                is MemberAccessExpressionSyntax { Parent: InvocationExpressionSyntax next } member
        )
        {
            yield return member.Name.Identifier.ValueText;
            call = next;
        }
    }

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

    [GeneratedRegex(@"^[0-9]{14}_")]
    private static partial Regex MigrationTimestampRegex();

    [GeneratedRegex(@"^(\w+\.)*(Ep\.|(?!I[A-Z])\w*Endpoint(With\w+)?(<|$))")]
    private static partial Regex EndpointBaseRegex();

    [GeneratedRegex(@"^@inject\b", RegexOptions.Multiline)]
    private static partial Regex InjectDirectiveRegex();

    [GeneratedRegex(
        @"\.(g(\.i)?|designer|generated)\.cs$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant
    )]
    private static partial Regex GeneratedFileRegex();

    [GeneratedRegex("/(bin|obj)/")]
    private static partial Regex BuildOutputRegex();
}
