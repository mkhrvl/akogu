# Domain conventions

## Entities and value objects

Model entities as classes with stable identity and behavior-controlled state. Expose changes through intention-named methods that preserve the invariants. Keep reference equality unless identifier equality is explicitly needed. Coordinate rules that span aggregates in the application handler.

```csharp
internal sealed class Foo
{
    private readonly List<FooItem> _items = [];

    public IReadOnlyCollection<FooItem> Items => _items.AsReadOnly();
    public FooStatus Status { get; private set; }

    public ErrorOr<Success> AddItem(FooItem item)
    {
        if (Status is FooStatus.Completed)
            return FooErrors.AlreadyCompleted;

        _items.Add(item);
        return Result.Success;
    }
}
```

Model value objects as immutable value-equality types, using records when their generated semantics match. Expose the scalar through a read-only `Value`, unwrap it at infrastructure and serialization boundaries, and override `ToString()` to return the textual form. Use dedicated serializer and ORM converters.

Introduce a value object when a primitive carries a normalization or validity rule that more than one place depends on, or when it travels between domain, handlers, and ports. Judge the cost by the readability of domain and handler code; converters and mapping at infrastructure and serialization boundaries are a one-time cost and do not count against it. A value object that enforces such a rule is an invariant, not speculative abstraction, so a "fewer moving parts" preference does not argue against it. Avoid static normalizer helpers over raw strings (`Codes.Normalize(value)`): every caller must remember to apply them, and the type cannot say whether a value is already normalized. Keep closed sets as enums and free text as strings.

Use raw `Guid` identifiers where scope makes confusion unlikely. Introduce a strongly typed identifier when several identifiers coexist, cross a domain boundary, or mixing them up would be costly; one that appears in routes or query strings implements `IParsable<T>` so binding works.

```csharp
internal readonly record struct FooId(Guid Value) : IParsable<FooId>
{
    public override string ToString() => Value.ToString();

    public static FooId Parse(string s, IFormatProvider? provider) => new(Guid.Parse(s, provider));

    public static bool TryParse(string? s, IFormatProvider? provider, out FooId result)
    {
        var parsed = Guid.TryParse(s, provider, out var value);
        result = new FooId(value);
        return parsed;
    }
}
```

## Enums and states

Use ordinary enums for small closed sets. Use distinct typed states when alternatives carry different mandatory data or operations that would otherwise become conditionally valid nullable properties, and smart-enum classes for alternatives sharing metadata or behavior. A switch is not a reason for a state hierarchy.

Serialize enums as stable string names in APIs, messages, and configuration by registering `JsonStringEnumConverter` in every serializer options instance (ASP.NET Core JSON options, FastEndpoints serializer options, each integration's options). The names become contract values. Store numbers in the database only for legacy schemas, external numeric codes, or a demonstrated need, with permanent explicit values. Map explicitly when CLR names must evolve independently of wire or storage values.

## Time

- `DateTimeOffset` for instants, normalized to UTC for persistence and comparison; a `Utc` suffix where it clarifies policy.
- `DateOnly` for calendar dates, `TimeOnly` for wall-clock times, `TimeSpan` for durations. Future local schedules keep the time-zone identifier with the local date and time.

The application captures the instant from `TimeProvider` once per logical operation and passes it to domain types, so one operation uses one consistent "now".

## Money

Represent amounts as `decimal`, never `double`. Document one rounding rule: the `MidpointRounding` mode and the stage where rounding happens (per line, per total, only at presentation). Pair amounts with a currency code whenever more than one currency or an external financial contract is possible; operations on mismatched currencies fail rather than convert silently.
