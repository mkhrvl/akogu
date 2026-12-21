using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using ArchUnitNET.Domain.Dependencies;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.Mvc.Controllers;
using static __NAME__.Tests.Architecture.ApplicationCode;
using Type = System.Type;

namespace __NAME__.Tests.Architecture;

public sealed partial class ConventionTests
{
    [Fact]
    public void Dependencies_are_stored_in_fields_not_captured_from_a_primary_constructor() =>
        ShouldBeEmpty(
            from type in Types
            from field in type.GetFields(Declared)
            where CapturedParameterRegex().IsMatch(field.Name)
            select $"{type.FullName}.{field.Name}",
            "Use a traditional constructor and a private readonly _camelCase field"
        );

    [Fact]
    public void Public_types_are_exposed_by_a_framework_or_a_registration() =>
        ShouldBeEmpty(
            Assemblies.SelectMany(FindNeedlesslyPublicTypes),
            "Declare the type internal, or add the framework that requires it public to IsPublicByDesign"
        );

    [Fact]
    public void Awaitable_methods_end_with_Async() =>
        ShouldBeEmpty(
            from method in Types.SelectMany(type => type.GetMethods(Declared))
            where
                !IsGenerated(method)
                && !method.IsSpecialName
                && IsAwaitable(method.ReturnType)
                && !method.Name.EndsWith("Async", StringComparison.Ordinal)
                && !IsWolverineHandler(method)
                && method.Name is not ("Main" or "<Main>$")
                && !IsDictatedByContract(method)
            select $"{method.DeclaringType!.FullName}.{method.Name}",
            "Suffix the method with Async, also when it returns a Task without the async keyword"
        );

    [Fact]
    public void No_method_is_async_void() =>
        ShouldBeEmpty(
            from method in Types.SelectMany(type => type.GetMethods(Declared))
            where
                method.ReturnType == typeof(void)
                && method.IsDefined(typeof(AsyncStateMachineAttribute))
            select $"{method.DeclaringType!.FullName}.{method.Name}",
            "Return a Task; exempt only a framework-mandated event handler that handles its own exceptions"
        );

    [Fact]
    public void Handlers_have_one_method_and_no_HTTP_contracts() =>
        ShouldBeEmpty(
            from type in TypesIn("Features")
            where HandlerRegex().IsMatch(type.Name) && !type.IsInterface && !IsHandlerShaped(type)
            select type.FullName,
            "A handler has one public HandleAsync(command, CancellationToken), or Handle for Wolverine, and never uses a *Request or *Response"
        );

    [Fact]
    public void Inbound_JSON_request_properties_are_nullable_and_not_required()
    {
        var nullability = new NullabilityInfoContext();
        ShouldBeEmpty(
            from type in TypesIn("Features")
            where
                type.Name.EndsWith("Request", StringComparison.Ordinal) && !IsOutboundContract(type)
            from property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            where
                !property
                    .GetCustomAttributes()
                    .Any(attribute =>
                        attribute.GetType().Namespace
                            is "FastEndpoints"
                                or "Microsoft.AspNetCore.Mvc"
                    )
                && (
                    property.IsDefined(typeof(RequiredMemberAttribute))
                    || nullability.Create(property).ReadState != NullabilityState.Nullable
                )
            select $"{type.FullName}.{property.Name}",
            "Put outbound contracts in the feature's Ports namespace. For inbound requests, use nullable JSON fields without required and mark route and query bindings explicitly."
        );
    }

    [Fact]
    public void Errors_come_from_a_catalog() =>
        ShouldBeEmpty(
            from entry in DependenciesOf("Domain", "Features")
            where
                entry.Dependency is MethodCallDependency { Target.FullName: "ErrorOr.Error" } call
                && ErrorFactoryRegex().IsMatch(call.TargetMember.Name)
                && !entry.Origin.EndsWith("Errors", StringComparison.Ordinal)
            select entry.Origin,
            "Define the error in an *Errors catalog and return the entry"
        );

    [Fact]
    public void Error_codes_are_namespaced_and_unique()
    {
        var errors = (
            from type in Types
            from field in type.GetFields(Declared)
            where field.IsStatic && field.FieldType.FullName == "ErrorOr.Error"
            let error = field.GetValue(null)
            select (
                type.Assembly,
                Field: $"{type.FullName}.{field.Name}",
                Code: (string)error.GetType().GetProperty("Code")!.GetValue(error)!
            )
        ).ToList();

        ShouldBeEmpty(
            errors
                .Where(error => !ErrorCodeRegex().IsMatch(error.Code))
                .Concat(
                    errors
                        .GroupBy(error => (error.Assembly, error.Code))
                        .Where(group => group.Count() > 1)
                        .SelectMany(group => group)
                )
                .Select(error => $"{error.Field}: {error.Code}"),
            "Give each error its own code in the form Foo.InvalidCode"
        );
    }

    [Fact]
    public void Domain_state_changes_only_through_methods() =>
        ShouldBeEmpty(
            from type in TypesIn("Domain")
            where !type.IsNestedPrivate
            from property in type.GetProperties(Declared)
            where
                property.SetMethod is { IsPrivate: false } setter && !IsInitOnly(setter)
                || ExposesMutableCollection(property)
            select $"{type.FullName}.{property.Name}",
            "Use a private setter and an intention-named method; expose a collection as IReadOnlyCollection<T> through AsReadOnly()"
        );

    [Fact]
    public void Value_objects_convert_explicitly_and_print_their_value() =>
        ShouldBeEmpty(
            from type in TypesIn("Domain")
            where
                type.GetMethods(BindingFlags.Public | BindingFlags.Static)
                    .Any(method => method.Name == "op_Implicit")
                || (
                    type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                        is [{ Name: "Value" }]
                    && type.GetMethod(nameof(ToString), Declared, []) is { } toString
                    && IsGenerated(toString)
                )
            select type.FullName,
            "Unwrap through Value instead of an implicit conversion, and override ToString(), because a record prints 'FooCode { Value = ABC }'"
        );

    [Fact]
    public void DateTime_properties_state_that_they_are_UTC() =>
        ShouldBeEmpty(
            from type in TypesIn("Domain", "Features")
            from property in type.GetProperties(Declared)
            where
                (Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType)
                    == typeof(DateTime)
                && !property.Name.EndsWith("Utc", StringComparison.Ordinal)
            select $"{type.FullName}.{property.Name}",
            "Use DateTimeOffset for an instant or DateOnly for a date; where a contract forces DateTime, end the name with Utc"
        );

    [Fact]
    public void Only_query_composition_helpers_return_queryables() =>
        ShouldBeEmpty(
            from method in TypesIn("Domain", "Features", "Infrastructure")
                .SelectMany(type => type.GetMethods(Declared))
            where
                !method.IsPrivate
                && !IsGenerated(method)
                && typeof(IQueryable).IsAssignableFrom(method.ReturnType)
                && method.ReturnType.Name != "DbSet`1"
                && !IsQueryCompositionHelper(method)
            select $"{method.DeclaringType!.FullName}.{method.Name}",
            "Execute the query before returning from this component. For reusable composition, use a static method that accepts an IQueryable<T> and returns a queryable."
        );

    [Fact]
    public void Routable_pages_declare_their_authorization() =>
        ShouldBeEmpty(
            from type in Types
            let attributes = type.GetCustomAttributes(inherit: true)
                .Select(attribute => attribute.GetType().FullName)
                .ToList()
            where
                attributes.Contains("Microsoft.AspNetCore.Components.RouteAttribute")
                && !attributes.Contains("Microsoft.AspNetCore.Authorization.AuthorizeAttribute")
                && !attributes.Contains(
                    "Microsoft.AspNetCore.Authorization.AllowAnonymousAttribute"
                )
            select type.FullName,
            "The page is the security boundary; add [Authorize(Policy = ...)] or [AllowAnonymous]"
        );

    private static bool IsPublicByDesign(Type type) =>
        type.GetMethods(Declared).Any(IsWolverineHandler)
        || type.Name is "Program"
        // The registration class through which a host composes a module.
        || (
            type is { IsAbstract: true, IsSealed: true }
            && type.Name.EndsWith("Module", StringComparison.Ordinal)
        )
        // The Razor compiler generates public components, and EF Core generates public migrations.
        || type.GetInterface("Microsoft.AspNetCore.Components.IComponent") is not null
        || type.BaseType?.FullName is "Microsoft.EntityFrameworkCore.Migrations.Migration";

    private static bool IsWolverineHandler(MethodInfo method) =>
        method is { Name: "Handle", IsPublic: true }
        && method.DeclaringType is { IsPublic: true } type
        && type.Name.EndsWith("Handler", StringComparison.Ordinal);

    private static IEnumerable<string> FindNeedlesslyPublicTypes(Assembly assembly)
    {
        var publicTypes = assembly
            .GetExportedTypes()
            .Where(type => !type.IsNested && !IsGenerated(type))
            .ToList();
        var exposed = new HashSet<Type>();
        var controllers = new ControllerFeature();
        new ControllerFeatureProvider().PopulateFeature([new AssemblyPart(assembly)], controllers);
        var pending = new Queue<Type>(publicTypes.Where(IsPublicByDesign));
        foreach (var controller in controllers.Controllers)
        {
            pending.Enqueue(controller.AsType());
        }

        while (pending.TryDequeue(out var type))
        {
            foreach (
                var part in type.GetGenericArguments()
                    .Concat(type.HasElementType ? [type.GetElementType()!] : [])
            )
            {
                pending.Enqueue(part);
            }

            var definition = type.IsGenericType ? type.GetGenericTypeDefinition() : type;
            if (definition.Assembly != assembly || !exposed.Add(definition))
            {
                continue;
            }

            foreach (var referenced in TypesInPublicSignatures(definition))
            {
                pending.Enqueue(referenced);
            }
        }

        return publicTypes.Where(type => !exposed.Contains(type)).Select(type => type.FullName!);
    }

    private static IEnumerable<Type> TypesInPublicSignatures(Type type)
    {
        const BindingFlags publicMembers =
            BindingFlags.Public
            | BindingFlags.Instance
            | BindingFlags.Static
            | BindingFlags.DeclaredOnly;

        return
        [
            .. type.BaseType is { } baseType ? [baseType] : Type.EmptyTypes,
            .. type.GetInterfaces(),
            .. type.GetNestedTypes(),
            .. type.GetConstructors()
                .SelectMany(constructor => constructor.GetParameters())
                .Select(p => p.ParameterType),
            .. type.GetMethods(publicMembers)
                .SelectMany(method =>
                    method.GetParameters().Select(p => p.ParameterType).Append(method.ReturnType)
                ),
            .. type.GetFields(publicMembers).Select(field => field.FieldType),
        ];
    }

    private static bool IsQueryCompositionHelper(MethodInfo method) =>
        method.IsStatic
        && method
            .GetParameters()
            .Any(parameter =>
                parameter.ParameterType.IsGenericType
                && parameter.ParameterType.GetGenericTypeDefinition() == typeof(IQueryable<>)
            );

    private static bool IsAwaitable(Type type) =>
        typeof(Task).IsAssignableFrom(type)
        || type == typeof(ValueTask)
        || (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ValueTask<>));

    private static bool IsDictatedByContract(MethodInfo method)
    {
        var type = method.DeclaringType!;
        return method.GetBaseDefinition() != method
            || (
                !type.IsInterface
                && type.GetInterfaces()
                    .Where(contract => !Assemblies.Contains(contract.Assembly))
                    .Any(contract =>
                        contract
                            .GetMethods()
                            .Any(member => member.Name == method.Name.Split('.')[^1])
                    )
            );
    }

    private static bool IsHandlerShaped(Type type) =>
        type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            is [var method]
        && (method.Name == "HandleAsync" || IsWolverineHandler(method))
        && method.GetParameters() is [.., var last]
        && last.ParameterType == typeof(CancellationToken)
        && !method
            .GetParameters()
            .Select(p => p.ParameterType)
            .Append(method.ReturnType)
            .Any(IsHttpContract);

    private static bool IsHttpContract(Type type) =>
        type.GetGenericArguments().Any(IsHttpContract)
        || (
            Assemblies.Contains(type.Assembly)
            && (
                type.Name.EndsWith("Request", StringComparison.Ordinal)
                || type.Name.EndsWith("Response", StringComparison.Ordinal)
            )
        );

    // A port's request is a payload the application sends, so it states what it always sets.
    private static bool IsOutboundContract(Type type) =>
        $"{type.Namespace}.".Contains(".Ports.", StringComparison.Ordinal);

    private static bool IsInitOnly(MethodInfo setter) =>
        setter.ReturnParameter.GetRequiredCustomModifiers().Contains(typeof(IsExternalInit));

    private static bool ExposesMutableCollection(PropertyInfo property) =>
        property is { GetMethod.IsPrivate: false, PropertyType.IsGenericType: true }
        && property.PropertyType.GetGenericTypeDefinition() is var definition
        && (
            definition == typeof(List<>)
            || definition == typeof(IList<>)
            || definition == typeof(ICollection<>)
            || definition == typeof(HashSet<>)
            || definition == typeof(ISet<>)
            || definition == typeof(Dictionary<,>)
            || definition == typeof(IDictionary<,>)
        );

    [GeneratedRegex("^<.+>P$")]
    private static partial Regex CapturedParameterRegex();

    [GeneratedRegex("(Command|Query)Handler$")]
    private static partial Regex HandlerRegex();

    [GeneratedRegex(@"^(Failure|Unexpected|Validation|Conflict|NotFound|Unauthorized|Forbidden)\(")]
    private static partial Regex ErrorFactoryRegex();

    [GeneratedRegex(@"^[A-Z]\w*(\.[A-Z]\w*)+$")]
    private static partial Regex ErrorCodeRegex();
}
