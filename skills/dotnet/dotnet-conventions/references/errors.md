# Domain errors and validation

## Expected failures

Represent expected business, validation, not-found, and conflict outcomes as result values rather than exceptions. Use the repository's established result abstraction; one result type per codebase. When the repository has none, use `ErrorOr<T>` unless project requirements indicate otherwise.

Choose the error type by what the caller did wrong, because it decides the HTTP status (see [HTTP](problem-details.md)):

| ErrorOr type | Use for |
| --- | --- |
| `Validation` | Malformed or structurally invalid input, including invalid values rejected by a factory |
| `Failure` | Well-formed input rejected by a business rule |
| `NotFound` | The addressed resource does not exist |
| `Conflict` | Duplicates, stale state, or an invalid concurrent transition |
| `Unauthorized` / `Forbidden` | Missing authentication / insufficient permission |

`NotFound` is only for the resource the request addresses, usually by its route. A request value that references a missing or unusable entity, such as an unknown or inactive branch code in the body, is `Validation` of that field: the caller fixes it by changing the value.

Reserve exceptions for programming-contract violations, broken invariants or corrupted state, unexpected infrastructure failures, and framework exception contracts. Catch only a specific exception the current boundary can recover from, translate, enrich, or compensate for. Keep the original as `InnerException` when wrapping. Log an exception once, at the boundary that handles it. Caller cancellation propagates as `OperationCanceledException`, never as a result error.

## Error catalogs

Every expected error carries a stable code (`Foo.InvalidCode`) that clients can react to without parsing messages or depending on property names. Keep codes free of credentials, tokens, keys, personal data, and downstream response bodies, and treat a code change as a contract change.

Define errors in an `internal static` catalog in its own same-named `*Errors.cs` file, owned by the domain concept, feature, or operation: `FooErrors`, `FooFeatureErrors`, or `CreateFooErrors`.

```csharp
internal static class FooErrors
{
    public static readonly Error InvalidCode =
        Error.Validation("Foo.InvalidCode", "Foo code must be 3 to 20 characters.");

    public static readonly Error AlreadyCompleted =
        Error.Failure("Foo.AlreadyCompleted", "A completed foo cannot be changed.");
}
```

FluentValidation rules set the same kind of code with `.WithErrorCode("Foo.NameRequired")`; the property name travels separately as the error's `name`, never as its code.

## Validation and construction

Validate transport shape at the boundary (required fields, lengths, formats, ranges) and enforce domain invariants and business rules in domain types. The two may overlap on purpose: early feedback at the edge, invariant protection at the core. Data-dependent conditions belong in the handler.

Construct externally sourced domain objects through validating factories so every successfully constructed value is valid. Use a private constructor that assigns already-valid values and a named factory that validates and normalizes. Name the primary result-returning factory `Create`; reserve `TryCreate` for `bool`/`out`, `Parse`/`TryParse` for text, and a domain name such as `CreatePending` or `Restore` for a materially different workflow.

```csharp
internal sealed record FooCode
{
    public string Value { get; }

    private FooCode(string value) => Value = value;

    public static ErrorOr<FooCode> Create(string value)
    {
        var normalizedValue = value.Trim();
        return normalizedValue.Length is < 3 or > 20
            ? FooErrors.InvalidCode
            : new FooCode(normalizedValue);
    }

    public override string ToString() => Value;
}
```
