# Project setup

The baseline for a new solution. In an existing repository, compare against it and propose the missing pieces one at a time.

## Layout

```text
<Name>.slnx
global.json
Directory.Build.props
Directory.Packages.props
.editorconfig
BannedSymbols*.txt                  # production bans, Clock also applies to tests
BannedSymbols.Tests.txt               # test-only bans
.csharpierignore
.config/dotnet-tools.json
.husky/                              # pre-commit formatting, pre-push verification
scripts/verify.sh                    # the local mirror of the CI build stage; --all adds integration tests
scripts/test-integration.sh          # selected integration tests, under the machine-wide lock
scripts/with-test-lock.sh            # the lock itself, identical in every repository
scripts/check-migrations.sh          # only with EF Core code-first
scripts/outdated.sh
src/<Name>.AppHost/                  # Aspire local orchestration
src/<Name>.ServiceDefaults/          # health checks, OpenTelemetry, service discovery
src/<Name>.MigrationService/         # only with EF Core code-first
src/<Name>.<App>/                    # Web, Api, Worker, ...
tests/<Name>.Tests.Unit/
tests/<Name>.Tests.Integration/
tests/<Name>.Tests.Architecture/
```

Use the `.slnx` solution format. Start with one application project organized by vertical slices; add projects for deployable units, modules with a real ownership boundary, or code that must be shared, not for layers.

## Build configuration

`global.json` sets the minimum SDK and the test runner. CI installs the SDK from this file (for example `actions/setup-dotnet` with `global-json-file`), so local and CI builds use the same feature band:

```json
{
  "sdk": { "version": "<current SDK>", "rollForward": "latestFeature", "allowPrerelease": false },
  "test": { "runner": "Microsoft.Testing.Platform" }
}
```

`Directory.Build.props` holds the settings shared by every project, and `Directory.Packages.props` every package version. NuGet audits direct and transitive packages by default from `net10.0`; lift a flagged transitive package with a `PackageVersion` entry.

`UseArtifactsOutput` collects build output under `artifacts/` at the repository root: `artifacts/bin/<project>/<configuration>/`, with the configuration in lowercase. Set it in `Directory.Build.props`; the SDK rejects it in a project file. List `artifacts/` in `.gitignore` and `.dockerignore`, and write other generated files there too, such as test results, migration scripts, and binary logs. When adopting it in an existing repository, update every `bin/` and `obj/` path in scripts, Dockerfiles, CI, and docs, then delete the old folders so path patterns cannot match stale builds.

When `nuget.config` lists more than one package source, add `<packageSourceMapping>` so each package ID pattern resolves from exactly one source (private prefixes to the private feed, `*` to nuget.org).

Warnings stay warnings locally so work in progress builds, and fail in CI: `scripts/verify.sh` and the CI build pass `-p:TreatWarningsAsErrors=true` to the build that performs the restore, so NuGet audit warnings fail too. `.editorconfig` severities decide what counts: `suggestion` never fails, `warning` fails CI. A newly published advisory then fails CI until the package is updated.

## Enforcement baseline

Install the checks after creating the solution and its application project:

```sh
<skill directory>/scripts/install-baseline.sh <repository> <Name> [<application project>]
```

The script copies `assets/baseline/` without overwriting: merge each file it reports as `kept` by hand, keeping the repository's recorded deviations. Then:

1. Add the architecture test project to the solution and `<InternalsVisibleTo Include="<Name>.Tests.Architecture" />` to the application project.
2. In `ApplicationCode.cs`, list every application or module assembly. In `PersistenceModelTests.cs`, return the application's contexts, or delete the file without EF Core.
3. Set the target framework and package versions to the current releases, and the shared branch in `scripts/check-migrations.sh` when it is not `origin/main`.
4. Run `scripts/verify.sh` until it passes. In an existing repository, agree with the user which findings to fix and which to exempt first: set an unwanted analyzer rule to `none`, and pass a test exemption to `ShouldBeEmpty` with its reason.

Put bans that only this repository needs in `BannedSymbols.<Repo>.txt`; production projects read every `BannedSymbols*.txt` except `BannedSymbols.Tests.txt`, so `BannedSymbols.txt` stays replaceable from the skill. When a new convention can be checked, add the check instead of a line of guidance.

## Analyzers and licenses

The built-in .NET analyzers and `Microsoft.CodeAnalysis.BannedApiAnalyzers` are the baseline. Add another analyzer package only for a rule they and the architecture tests cannot express, and only when its license permits commercial use and AI coding agents reading its diagnostics. Do not add `SonarAnalyzer.CSharp` to new projects: the SONAR Source-Available License excludes AI tools ingesting or interpreting its output. Keep it where a project already has it, and use Sonar's own MCP server for agent access to Sonar analysis.

Check the license of every new package or tool before adding it; several common .NET libraries turned commercial in a recent major version.

## Local tools

Pin tools in a local manifest at `.config/dotnet-tools.json` (`dotnet new tool-manifest -o .config`; without `-o`, .NET 10 writes it to the repository root) so every clone and CI run uses the same versions; `dotnet tool restore` installs them.

| Tool | Package | Use |
| --- | --- | --- |
| CSharpier | `csharpier` | The only C# formatter: `dotnet csharpier format <paths>` after edits, `dotnet csharpier check .` in CI. `.csharpierignore` excludes migrations and generated code. |
| Husky.Net | `husky` | Git hooks. Run `dotnet husky install` once per clone. |
| dotnet-outdated | `dotnet-outdated-tool` | `scripts/outdated.sh` runs `dotnet outdated --recursive` to report stale packages for a deliberate update pass. |
| Aspire CLI | `aspire.cli` | Creates, runs, and inspects the AppHost (`aspire start`, `aspire ps`); see the `aspire-orchestration` skill. |
| EF Core CLI | `dotnet-ef` | Only with EF Core: scaffolds migrations and generates deployment scripts. |

The pre-commit hook formats staged C# files as a safety net; formatting still happens during the work, before review. The pre-push hook runs `scripts/verify.sh` and rejects edits to migrations already on the shared branch. `HUSKY=0` skips hooks, for CI or emergencies. In a repository that already uses Node, also scan staged files for secrets with a `secretlint` pre-commit task.

`scripts/verify.sh` runs what the CI build stage runs. Integration tests need Docker and run in a separate CI stage, locally through `scripts/verify.sh --all` or `scripts/test-integration.sh` (see [testing](testing.md)). Keep these script names in every repository. When deployment consumes published output, CI also runs `dotnet publish -c Release` for each deployable project.

## Aspire AppHost and ServiceDefaults

Local development runs through an Aspire AppHost that owns the resource graph: the application, databases, caches, queues, and local stand-ins such as a mail catcher. Scaffold with `aspire new` or `aspire init` (see the `aspire-init` skill); run with `aspire start`, never `dotnet run` on the AppHost. Every service project calls `builder.AddServiceDefaults()` for health checks, OpenTelemetry, and service discovery. Remove the template's `AddStandardResilienceHandler()` from `ConfigureHttpClientDefaults` and configure resilience per client, and map health endpoints for deployment as described in [HTTP](http.md).

Keep local-only settings in AppHost configuration and user secrets. The AppHost passes values to projects through resource references and environment variables rather than reading their `appsettings` files.

## MigrationService

With EF Core code-first, add a worker project that applies migrations and exits. The AppHost starts the application only after it completes successfully, so the application never migrates at startup:

```csharp
var database = builder.AddSqlServer("sql").AddDatabase("app");

var migrations = builder.AddProject<Projects.Foo_MigrationService>("migrations")
    .WithReference(database)
    .WaitFor(database);

builder.AddProject<Projects.Foo_Web>("web")
    .WithReference(database)
    .WaitForCompletion(migrations);
```

`WaitForCompletion` requires exit code 0. Through .NET 10 an exception thrown from a `BackgroundService` still exits with 0, and this worker catches its failure to log it, so it sets a non-zero exit code itself:

```csharp
public sealed class MigrationWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IHostApplicationLifetime _lifetime;
    private readonly ILogger<MigrationWorker> _logger;

    public MigrationWorker(
        IServiceScopeFactory scopeFactory,
        IHostApplicationLifetime lifetime,
        ILogger<MigrationWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _lifetime = lifetime;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            await db.Database.MigrateAsync(stoppingToken);
            _logger.LogInformation("Database migrations applied");
        }
        catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
        {
            _logger.LogCritical(exception, "Database migration failed");
            Environment.ExitCode = 1;
        }
        finally
        {
            _lifetime.StopApplication();
        }
    }
}
```

Its `Program.cs` registers the context through the Aspire client integration (for example `builder.AddSqlServerDbContext<AppDbContext>("app")`) and the worker. With several contexts, the worker migrates each in turn, typically through one migrator per module resolved from DI. Production does not run the MigrationService: generate a reviewed idempotent script with `dotnet ef migrations script --idempotent` and apply it in a controlled deployment step.

## Repository guidance

Create `AGENTS.md` with a pointer to this skill for C# work, copy the skill into `.agents/skills/` so every agent working in the repository has it, exclude that folder in `.csharpierignore` so the copy stays identical to its source, and record only project-specific decisions in `docs/guides/` and ADRs. List each deliberate deviation from this skill in the guide `AGENTS.md` points to, citing its ADR, so agents treat it as settled.
