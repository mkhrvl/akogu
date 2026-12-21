# FastEndpoints conventions

Use the framework for routing, binding, validation, and response sending, and keep the rest of the code on the shared conventions.

## Endpoint members

`ThrowError` and `AddError` with `ThrowIfAnyErrors` report only a request field's failure found in the handler (see “Handler-side field failures”). For a business, not-found, or conflict outcome, return a result from domain or handler code and send it through the shared `ToProblem(HttpContext)` mapping (see [error mapping](fastendpoints-setup.md)).

Send responses through `Send.*`, and expected-error results through `await Send.ResultAsync(errors.ToProblem(HttpContext))`.

A slice in `Features/Foos/CreateFoo/`, one file per type:

```csharp
// CreateFooRequest.cs
internal sealed record CreateFooRequest
{
    public string? Code { get; init; }
}

// CreateFooResponse.cs
internal sealed record CreateFooResponse(Guid Id);

// CreateFooValidator.cs
internal sealed class CreateFooValidator : Validator<CreateFooRequest>
{
    public CreateFooValidator()
    {
        RuleFor(x => x.Code).NotEmpty().WithErrorCode("Foo.CodeRequired");
    }
}

// CreateFooEndpoint.cs
internal sealed class CreateFooEndpoint : Endpoint<CreateFooRequest, CreateFooResponse>
{
    private readonly AppDbContext _db;

    public CreateFooEndpoint(AppDbContext db)
    {
        _db = db;
    }

    public override void Configure()
    {
        Post("/foos");
    }

    public override async Task HandleAsync(CreateFooRequest request, CancellationToken ct)
    {
        var foo = Foo.Create(request.Code!);
        if (foo.IsError)
        {
            await Send.ResultAsync(foo.Errors.ForField(nameof(CreateFooRequest.Code)).ToProblem(HttpContext));
            return;
        }

        _db.Foos.Add(foo.Value);
        await _db.SaveChangesAsync(ct);
        Logger.LogInformation("Created foo {FooCode}", foo.Value.Code);

        await Send.CreatedAtAsync<GetFooEndpoint>(
            new { id = foo.Value.Id },
            new CreateFooResponse(foo.Value.Id.Value),
            cancellation: ct);
    }
}
```

## Validators

`Validator<TRequest>` instances are singletons: inject only singleton-safe dependencies and keep them to transport rules. Give every rule a stable code with `WithErrorCode`. Request validation failures use the framework's own error flow: it short-circuits before `HandleAsync` with the [validation status](problem-details.md), in the shared error format. Field failures the endpoint finds itself take the same flow.

## Handler-side field failures

A request value can prove invalid only through I/O a validator must not do, such as a body reference that does not resolve ([domain](errors.md)). Report it against its field through the validation flow, so it shares the validator's status and format:

```csharp
var branch = await _branchDirectory.GetActiveAsync(branchCode, ct);
if (branch.IsError)
    ThrowError(r => r.BranchCode, branch.FirstError.Description, branch.FirstError.Code);
```

Only a `Validation` error takes this path. When a shared lookup reports the reference as `NotFound`, the caller re-catalogs it as its own `Validation` error first, because `ForField` keeps the error's type and `ToProblem` would send it as `404`. `ThrowError` is `[DoesNotReturn]`, so nullable analysis continues past it. With several independent field checks, call `AddError` for each and then `ThrowIfAnyErrors()`, so the caller sees every invalid field at once. An extracted handler cannot throw into the endpoint; it returns the error with [`ForField`](architecture.md), and the endpoint sends it through `ToProblem`.
