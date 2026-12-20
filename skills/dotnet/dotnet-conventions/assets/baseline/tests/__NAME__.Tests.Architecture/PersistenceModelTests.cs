using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using static __NAME__.Tests.Architecture.ApplicationCode;

namespace __NAME__.Tests.Architecture;

public sealed class PersistenceModelTests
{
    [Fact]
    public void Enums_are_stored_as_strings() =>
        ShouldBeEmpty(
            from property in Properties()
            where Unwrap(property.ClrType).IsEnum && StoredType(property) != typeof(string)
            select Describe(property),
            "Use HasConversion<string>(); exempt a legacy or external numeric code with permanent explicit values"
        );

    [Fact]
    public void Decimals_have_an_explicit_precision() =>
        ShouldBeEmpty(
            from property in Properties()
            where
                StoredType(property) == typeof(decimal)
                && property.GetPrecision() is null
                && property.FindAnnotation(RelationalAnnotationNames.ColumnType) is null
            select Describe(property),
            "Set HasPrecision(precision, scale)"
        );

    /// <summary>One entry per context, configured as in production. Reading the model opens no connection.</summary>
    private static IEnumerable<DbContext> CreateContexts() =>
        throw new NotImplementedException(
            "Return the application's contexts, or delete this file without EF Core."
        );

    private static List<IProperty> Properties() =>
        [
            .. CreateContexts()
                .SelectMany(context =>
                    context.GetService<IDesignTimeModel>().Model.GetEntityTypes()
                )
                .SelectMany(entity => entity.GetDeclaredProperties()),
        ];

    private static Type StoredType(IProperty property) =>
        Unwrap(property.GetTypeMapping().Converter?.ProviderClrType ?? property.ClrType);

    private static Type Unwrap(Type type) => Nullable.GetUnderlyingType(type) ?? type;

    private static string Describe(IProperty property) =>
        $"{property.DeclaringType.DisplayName()}.{property.Name}";
}
