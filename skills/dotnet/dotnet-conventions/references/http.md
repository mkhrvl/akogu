# HTTP conventions

## Inbound endpoints

Follow the repository's established endpoint style: controllers, minimal APIs, or FastEndpoints. Mixing a second style into an existing API needs a deliberate decision, not a single change. When a new project has no API convention yet, suggest FastEndpoints and let the user choose. When the repository uses FastEndpoints, also read [FastEndpoints](fastendpoints.md).

Whatever the framework, keep each operation's `*Request`, `*Response`, and optional `*Validator` in its feature slice, laid out as in [slice files](architecture.md), and omit contracts that do not exist. With minimal APIs, give each operation its own endpoint class or static handler in the slice; with controllers, keep actions thin adapters over the slice. Endpoint contracts are feature-specific; duplicate rather than share across independently evolving endpoints.

Use FluentValidation so an omitted JSON field and an explicit `null` take the same validation path. Document requiredness in OpenAPI independently of C# nullability: `Microsoft.AspNetCore.OpenApi` for controllers and minimal APIs, the FastEndpoints OpenAPI package in FastEndpoints repositories. Validators check transport rules; database or external I/O in a validator is reserved for a rule that genuinely belongs at the boundary.

Require authentication by default through a fallback authorization policy. Public routes, such as health probes, opt out explicitly with `AllowAnonymous()`. Implement API-key or custom credentials as ASP.NET Core authentication schemes so authorization sees a real principal. UI-level permission checks are for usability; the entry point enforces the policy.

For response errors and status codes, use [Problem Details](problem-details.md).

## Production boundary

Apply each item when its trigger holds, and decide whether the application or the edge proxy owns it:

- **Behind a proxy or load balancer**: configure `ForwardedHeaders` with the known proxies or networks, before middleware that reads scheme or client IP.
- **HTTPS**: `UseHttpsRedirection()` and `UseHsts()` outside `Development`, unless the proxy terminates TLS and enforces them.
- **Browser clients from other origins**: a named CORS policy with an explicit origin allowlist; never allow any origin together with credentials.
- **Public or partner-facing APIs**: `AddRateLimiter()` with a partition per client or API key, and request body size limits sized to the largest legitimate payload.
- **Cookie authentication**: antiforgery on unsafe methods, and Data Protection keys persisted to shared storage when more than one instance runs or instances restart.
- **Browser-rendered responses**: security headers (`Content-Security-Policy`, `X-Content-Type-Options: nosniff`, `Referrer-Policy`, frame restrictions).

Health endpoints: the ServiceDefaults template maps `/health` and `/alive` only in `Development`. For deployed probes, map liveness (process up, no dependency checks) and readiness (dependencies reachable) explicitly, call `AllowAnonymous()` on them because the fallback policy otherwise returns `401`, return status only without check details, and restrict exposure to the orchestrator's network or port.
