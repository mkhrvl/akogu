using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

internal static class Program;

namespace Sample.Web.Features.Orders
{
    public sealed class OrdersController : ControllerBase
    {
        public ActionResult<OrderResponse> Post(OrderRequest request) =>
            Ok(new OrderResponse(request.Code));
    }

    public sealed record OrderRequest(string? Code);

    public sealed record OrderResponse(string? Code);

    internal static class Queries
    {
        internal static IQueryable<int> Active(this IQueryable<int> source) =>
            source.Where(value => value > 0);

        internal static IQueryable<long> Project(IQueryable<int> source) =>
            source.Select(value => (long)value);

        internal static IQueryable<T> Filter<T>(IQueryable<T> source) => source;

        internal static void Register(IServiceCollection services)
        {
            // services.AddOptions<Fake>().BindConfiguration("Fake");
            services.AddOptions<OrderOptions>().BindConfiguration("Orders").ValidateOnStart();
            services.AddOptionsWithValidateOnStart<OrderOptions>().BindConfiguration("Orders");
        }
    }

    internal sealed class OrderOptions;
}

namespace Sample.Web.Features.Orders.Ports
{
    internal sealed record SendOrderRequest(string Code);

    internal interface ISender
    {
        void Send(SendOrderRequest request);
    }
}

namespace Sample.Web.Features.Orders
{
    internal sealed record Summary(int Count)
    {
        internal bool HasItems() => Count > 0;

        internal int Total => Count;
    }
}

namespace Sample.Web.Features.Orders.GetOrder
{
    internal abstract class Endpoint<TRequest>
    {
        protected ILogger? Logger { get; init; }
    }

    internal sealed class GetOrderEndpoint : Endpoint<int>
    {
        internal void Log() => Logger?.LogInformation("Read order");
    }

    internal sealed class LoggingFilter : IEndpointFilter
    {
        private readonly ILogger<LoggingFilter> _logger;

        public LoggingFilter(ILogger<LoggingFilter> logger)
        {
            _logger = logger;
        }

        public ValueTask<object?> InvokeAsync(
            EndpointFilterInvocationContext context,
            EndpointFilterDelegate next
        )
        {
            _logger.LogInformation("Filtered");
            return next(context);
        }
    }
}
