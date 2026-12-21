---
name: dotnet-conventions
description: Use for C# changes and reviews, or .NET project and solution setup.
---

# .NET conventions

Follow repository guidance, ADRs and established patterns first. Keep local equivalents. Report undocumented gaps as suggestions scoped to the change.

## Checks

- With the baseline (`ApplicationCode.cs` in architecture tests), build and run those tests after edits. Fix diagnostics. Document deliberate exemptions beside the check.
- Otherwise run local checks. For uncovered conventions, consult this skill’s `scripts/list-enforced-rules.sh --summary` (`--tests` for test-only work, `--all` for remedies). Offer the [baseline](references/project-setup.md) for existing projects and install it for new solutions.

## Decisions

Read only the references matching decisions in scope, before editing or reviewing.

| Decision | Reference |
| --- | --- |
| Types, members, comments, async, cancellation, workers | [C#](references/csharp.md) |
| Slices, endpoints vs handlers, commands, queries, ports, modules | [Architecture](references/architecture.md) |
| Logging, metrics, options, DI, abstractions | [Application](references/application.md) |
| Expected failures, validation, error codes | [Errors](references/errors.md) |
| Entities, value objects, identifiers, enums, time, money | [Domain](references/domain.md) |
| EF Core, transactions, migrations | [Persistence](references/persistence.md) |
| Dapper, raw SQL, stored procedures | [Dapper](references/dapper.md) |
| Wolverine handlers, messaging, outbox, retries | [Wolverine](references/wolverine.md) |
| Blazor components, pages, forms, rendering | [Blazor](references/blazor.md) |
| Inbound HTTP, production security, health probes | [HTTP](references/http.md) |
| Error responses, status mapping, exception handling | [Problem Details](references/problem-details.md) |
| External HTTP calls and resilience | [HTTP clients](references/http-clients.md) |
| FastEndpoints endpoints and validators | [FastEndpoints](references/fastendpoints.md) |
| FastEndpoints error mapping or startup | [Configuration](references/fastendpoints-setup.md) |
| .NET test structure, naming, fixtures, execution | [Testing](references/testing.md) |
| Projects, build, analyzers, tools, orchestration | [Project setup](references/project-setup.md) |

Use the `testing` skill for general test design and scope.
