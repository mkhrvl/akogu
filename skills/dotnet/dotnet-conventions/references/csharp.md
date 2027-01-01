# C# conventions

## Types and visibility

Declare classes and record classes `internal sealed` by default; other type kinds (interfaces, enums, structs, static classes) default to `internal`. Make a type `public` only when another assembly consumes it or a framework requires it, and leave a class unsealed only when it is designed for inheritance. For [Wolverine](wolverine.md), account for the separate assembly that calls the handler. Test projects reach internal types through `<InternalsVisibleTo Include="<Name>.Tests.Unit" />` and equivalent entries in the production project.

Keep top-level types separate unless they form one immutable snapshot or a primary request and the subtypes used only by that request.

## Constructors and dependencies

Use traditional constructors for any type that receives dependencies: handlers, endpoints, services, adapters, middleware, workers, and test helpers. Razor components are the exception ([Blazor](blazor.md)).

Primary constructors fit records and pure pass-through types whose parameters only flow to a base constructor or initializers, such as `class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)`.

Validate arguments of public reusable types, uncontrolled callers, and external values. Non-nullable dependencies supplied only by the DI container need no null guards.

## Records and initialization

Use records for immutable Commands, Queries, Results, and value-like contracts. Choose positional or nominal form by readability at both declaration and construction sites: positional for trivial contracts where each argument stays obvious; nominal with named initialization for many members, repeated primitives, optional values, or evolving fields.

Use `required` for mandatory object-initialized properties, nullable properties for optional values, and initializers for intentional defaults. `required` enforces initialization, nullability says whether `null` is valid, and validation decides structural or business validity; keep the three distinct rather than adding placeholder defaults to quiet nullable analysis. Keep collections non-nullable and initialized to `[]` when omission means no items; make one nullable only when omitted and empty differ.

For inbound JSON, let [request validation](http.md) handle omissions. System.Text.Json rejects a missing `required` property before validation runs.

## Expressions

As a rule of thumb, when several forms would work, write the one that names the intent, so a reader can tell the choice was deliberate. For example, prefer `string.Empty` to `""`, `is null` to `== null`, and `string.IsNullOrWhiteSpace(value)` to a hand-written check; judge other cases by the same test. Use the plain form where the language requires it: `""` in constants, patterns, attributes, and default parameters, and `== null` in expression trees such as EF Core queries.

Use `var` when construction or a simple transformation makes the type apparent; state the type when the result shape, nullability, or domain meaning benefits from being visible. Use collection expressions when the target type is clear and no comparer, capacity, or specialized construction is needed. Use expression bodies for trivial forwarding, formatting, or error definitions, and block bodies for branching, validation, data access, or orchestration.

## Member order and helpers

Group related methods. Order private helpers by first caller, or by responsibility across substantial workflows.

Use a local function only when it is small, algorithmic, used by one method, and clearer beside its caller: parsing, traversal, formatting, or calculation details. Use a private method for I/O, mapping, validation, persistence, communication, domain behavior, substantial branching, or behavior that may grow independently. Endpoints, handlers, and workers default to private methods.

## Comments

Comment only what a reader would otherwise get wrong: a non-obvious why, constraint, workaround, trade-off, or external quirk. Write it as a short `//` beside the code it explains. A reason recorded in an ADR stays in the ADR.

## Async and cancellation

Propagate cancellation wherever it stays meaningful. Endpoints, handlers, workers, and consumers accept the framework token; repositories, HTTP clients, database and file operations, and cancellable helpers accept and pass it on; long CPU loops check it periodically. Short mapping, validation, formatting, and domain methods take no token. After a commit or external side effect, decide deliberately whether cleanup or reconciliation must continue despite caller cancellation.

Use `ValueTask` only for a required contract or a measured allocation win on a hot path that often completes synchronously.

Use plain `await` in application code; reserve `ConfigureAwait(false)` for reusable libraries.

Every asynchronous operation is either awaited or handed to an explicit owner that observes exceptions, bounds concurrency, honors cancellation, and participates in shutdown: a bounded hosted queue or task tracker for process-local work, or an outbox, broker, or durable job for work that must survive a crash.

## Background services

A `BackgroundService` runs its loop directly in `ExecuteAsync`. An unhandled exception stops the whole host by default, so a long-running loop catches, logs, and continues per iteration, and lets `OperationCanceledException` from the stopping token end the loop. Wait between iterations with `PeriodicTimer` or a `TimeProvider`-based delay. A one-shot worker that must signal failure to its orchestrator sets `Environment.ExitCode` to non-zero before stopping the application. Through .NET 10 a thrown exception alone exits with code 0 (from .NET 11 the host exits non-zero), and a worker that catches its own failure must set the code on every version.
