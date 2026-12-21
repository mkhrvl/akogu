# FastEndpoints error mapping and configuration

## Error results

Build the shared `ToProblem` on `FastEndpoints.ProblemDetails`, so validator failures, handler results, the exception handler, and status pages share one formatter and its configured transformers:

```csharp
internal static class ProblemExtensions
{
    private const string GeneralErrorsField = "GeneralErrors";

    public static IResult ToProblem(this IReadOnlyList<Error> errors, HttpContext context, int? statusCode = null)
    {
        var problem = new ProblemDetails(errors.Select(ToFailure).ToList(), statusCode ?? StatusFor(errors[0].Type))
        {
            Instance = context.Request.Path,
            TraceId = context.TraceIdentifier,
        };
        return TypedResults.Json(problem, statusCode: problem.Status, contentType: "application/problem+json");
    }

    public static IResult ToProblem(this Error error, HttpContext context, int? statusCode = null) =>
        new[] { error }.ToProblem(context, statusCode);

    private static ValidationFailure ToFailure(Error error) =>
        new(error.Metadata?.TryGetValue("name", out var name) == true ? (string)name : GeneralErrorsField, error.Description)
        {
            ErrorCode = error.Code,
        };

    private static int? StatusFor(ErrorType type) => type switch
    {
        ErrorType.Validation => null,
        ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorType.Forbidden => StatusCodes.Status403Forbidden,
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        ErrorType.Failure => StatusCodes.Status422UnprocessableEntity,
        _ => StatusCodes.Status500InternalServerError,
    };
}
```

A `null` status applies the configured `Errors.StatusCode`, and `GeneralErrorsField` repeats the framework's default, because both getters are internal. Wrap the result in `TypedResults.Json` as shown: a `ProblemDetails` returned directly as an `IResult` is sent as `application/json`.

The exception handler and status pages send the same result:

```csharp
// IExceptionHandler.TryHandleAsync, after logging once
await GeneralErrors.Unexpected.ToProblem(context).ExecuteAsync(context);

// Program.cs
app.UseStatusCodePages(pages =>
{
    var context = pages.HttpContext;
    var error = context.Response.StatusCode switch
    {
        StatusCodes.Status404NotFound => GeneralErrors.RouteNotFound,
        StatusCodes.Status405MethodNotAllowed => GeneralErrors.MethodNotAllowed,
        _ => GeneralErrors.RequestFailed,
    };
    return error.ToProblem(context, context.Response.StatusCode).ExecuteAsync(context);
});
```

## Configuration

- For the default error format, configure error responses so validation failures emit it with each error's `code` and the RFC 9110 `type` and `title` (FastEndpoints defaults to an RFC 7231 link and "Bad Request"; `TypeValue`/`TitleValue` do not override them, the transformers do):

  ```csharp
  app.UseFastEndpoints(c => c.Errors.UseProblemDetails(p =>
  {
      p.IndicateErrorCode = true;
      p.TypeTransformer = problem => ProblemTypes.TypeFor(problem.Status);
      p.TitleTransformer = problem => ProblemTypes.TitleFor(problem.Status);
  }));
  ```
- Endpoints are secure by default; public routes call `AllowAnonymous()` explicitly and protected ones declare their policies in `Configure()`.
- Endpoint auto-discovery is the framework's registration model and an accepted exception to explicit registration. In a modular solution, set `DisableAutoDiscovery` and list each enabled module's assembly so composition stays visible in `Program.cs`.
- Register `JsonStringEnumConverter` in `c.Serializer.Options`.
