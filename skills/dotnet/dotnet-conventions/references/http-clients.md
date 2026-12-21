# Outbound HTTP

## Outbound clients

Register each external system as a typed or named `HttpClient` through `IHttpClientFactory`. The consuming feature owns the port, its narrow contracts, and the options; the `Infrastructure` registration owns the adapter, `AddHttpClient`, base address, authentication handler, serializer settings, timeouts, and resilience.

Adapters expose narrow application-facing request and result types behind the port. `HttpResponseMessage`, wire DTOs, vendor errors, serializer attributes, and status interpretation stay inside the adapter. Translate anticipated remote outcomes into operation-specific cases (accepted, rejected, conflict, not found, rate limited, temporarily unavailable); let unexpected transport or protocol failures propagate, or wrap them in an application-neutral exception carrying the original and non-sensitive context.

Inspect statuses explicitly when the contract defines outcomes, including distinct successes such as `202` and `204`. `EnsureSuccessStatusCode()` fits only when every non-success is uniformly unexpected.

Each integration owns one configured System.Text.Json `JsonSerializerOptions` instance for its naming, enums, converters, and dates, reused and never mutated after first use. Map explicitly between wire DTOs and domain or application types; serializing domain entities or public API contracts straight to a vendor couples them to it.

Dispose every request, response, and stream an adapter creates. Buffered operations return mapped contracts; streaming transfers ownership through a focused disposable wrapper using `HttpCompletionOption.ResponseHeadersRead`, never a bare `Stream` or `HttpResponseMessage`.

## Resilience

Configure resilience on each named or typed `HttpClient`, not globally across all outbound clients. Use `AddStandardResilienceHandler()` as the default pipeline and disable retries for unsafe HTTP methods with `Retry.DisableForUnsafeHttpMethods()`. Read settings from validated options through the service provider:

```csharp
services.AddHttpClient<IFooClient, FooClient>((sp, client) =>
        client.BaseAddress = sp.GetRequiredService<IOptions<FooOptions>>().Value.BaseUrl)
    .AddStandardResilienceHandler()
    .Configure((resilience, sp) =>
    {
        var options = sp.GetRequiredService<IOptions<FooOptions>>().Value;
        resilience.Retry.DisableForUnsafeHttpMethods();
        resilience.AttemptTimeout.Timeout = options.AttemptTimeout;
        resilience.CircuitBreaker.SamplingDuration = options.CircuitBreakerSamplingDuration;
        resilience.TotalRequestTimeout.Timeout = options.TotalTimeout;
    });
```

The standard pipeline validates its options on first use: `CircuitBreaker.SamplingDuration` must be at least twice `AttemptTimeout`, and `TotalRequestTimeout` must exceed `AttemptTimeout`. Enforce the same relationships in the integration's options validator so a bad combination fails at startup, not on the first request.

Configure retry counts, attempt timeout, total timeout, circuit-breaker behavior, and concurrency limits per downstream dependency from its documented behavior, latency, SLA, and idempotency guarantees. Each integration earns its own values; copying another integration's timeouts or retry counts for consistency gives neither the right ones. Retry an unsafe method only when the downstream operation has an explicit idempotency guarantee, sending the same idempotency key on every attempt.

Treat a timeout or dropped connection as indeterminate: the remote side may have completed the operation. Longer recovery belongs in a durable outbox, queue, or scheduled retry that records attempts and outcomes. Cancellation and shutdown end retries rather than counting as transient failures.
