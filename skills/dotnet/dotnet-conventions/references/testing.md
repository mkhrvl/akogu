# .NET testing conventions

## Stack

- xUnit v3 on Microsoft Testing Platform.
- AwesomeAssertions (Apache-2.0) where it improves failure messages; plain `Assert` for trivial checks.
- NSubstitute (BSD-3-Clause) when a mock is warranted. Mocking internal interfaces needs `<InternalsVisibleTo Include="DynamicProxyGenAssembly2" />` in the production project.
- Testcontainers for relational and other provider-backed integration tests, with Respawn (Apache-2.0) to reset data between tests.
- `WebApplicationFactory<TProgram>` for HTTP pipeline tests.
- `FakeTimeProvider` (`Microsoft.Extensions.Time.Testing`) for time-dependent behavior; no hand-written fixed-time `TimeProvider` subclasses.
- ArchUnitNET for architecture tests, installed with the [enforcement baseline](project-setup.md).

`global.json` selects the platform (see [project setup](project-setup.md)); each test project is an executable:

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <IsPackable>false</IsPackable>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="xunit.v3.mtp-v2" />
    <PackageReference Include="AwesomeAssertions" />
    <PackageReference Include="Microsoft.Extensions.TimeProvider.Testing" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\..\src\<Name>.<App>\<Name>.<App>.csproj" />
  </ItemGroup>

  <ItemGroup>
    <Using Include="Xunit" />
  </ItemGroup>
</Project>
```

## Projects and test levels

Split tests into `*.Tests.Unit`, `*.Tests.Integration`, and `*.Tests.Architecture` projects, created only when they have meaningful tests. Each level owns its failure modes:

- **Unit**: domain rules, normalization, state transitions, validators, isolated application behavior.
- **Integration**: EF Core mappings, queries, constraints, transactions, and migrations against the real provider; routing, authentication, binding, serialization, error format (including the `application/problem+json` content type on every error path), and status translation through `WebApplicationFactory`; outbound clients against stubbed HTTP.
- **Architecture**: project references, dependency direction, and every convention a tool can check. Keep each check from passing on an empty match, and give it a message that says what to do instead.

## Structure and naming

Mirror production feature paths inside each test project. Keep feature-specific builders and fixtures beside their tests; put reusable host factories, database setup, and stubs in a `TestSupport` folder.

Name test classes after the type, feature, or endpoint under test. Name methods `Operation_outcome_when_condition`, keeping only the condition that distinguishes the behavior: `Create_returns_error_when_code_is_blank`, `Post_persists_foo_and_returns_created`.

Separate the arrange, act, and assert phases with blank lines rather than phase comments. One primary act per focused test; several assertions on one outcome are fine. Assert expected errors by their catalog code, not their message.

## Doubles and data

Prefer real deterministic collaborators and small behavior-focused fakes. Use a mock to verify a meaningful external interaction, such as the request sent to a client or a published message; otherwise assert observable state. Create mutable doubles fresh per test.

Builders create valid objects by default and each test overrides only scenario-relevant values; make invalid inputs deliberate and visibly named. Use fixed values unless uniqueness matters.

## Asynchronous and database tests

Pass `TestContext.Current.CancellationToken` to cancellable calls in tests (xUnit analyzer xUnit1051 flags the rest).

Synchronize on the actual event or state (`TaskCompletionSource<T>`, channels, instrumented dependencies) rather than arbitrary delays. When nothing direct is available, poll the observable result at a short interval with a bounded timeout. Every wait has a timeout as a safety guard.

Integration test projects own a collection-scoped database container that migrates once. Reset application tables before each test while preserving migration history. Classes sharing that database share an xUnit collection so they run serially; unrelated collections stay parallel. Create factories, clients, and contexts per test, through fixture helpers so connection settings stay consistent.

## Commands

```sh
dotnet test --project path/to/Tests.Unit.csproj --filter-method "Namespace.Type.Method"
./scripts/test-integration.sh [<project>] --filter-class "Namespace.Type"
./scripts/verify.sh --all
```

Run integration tests through the repository's scripts, which hold a machine-wide lock: parallel agent sessions otherwise start enough database containers to stall each other. Run them in the background, since a run may queue. `scripts/with-test-lock.sh <command>` covers any other command that starts test containers. A suite with no test activity for 10 minutes is killed and leaves a dump in `artifacts/test/`. Every scripted run saves its results as a `.trx` file in `artifacts/test/`. Read failed test names from there (`rg -o --no-ignore '<UnitTestResult [^>]*outcome="Failed"' artifacts/test`) instead of rerunning.

Run the affected integration classes while working, and the full suite once, on the finished branch before it merges.
