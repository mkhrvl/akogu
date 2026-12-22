using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Sample.Web.Features.Orders
{
    [NonController]
    public sealed class AccidentalController;

    internal sealed record InvalidRequest(string Code);

    internal interface IPort
    {
        IQueryable<int> GetOrders();
    }

    internal sealed class Repository
    {
        internal IQueryable<int> Get(IQueryable<int> input) => input;

        internal static IQueryable<int> FromContext(Infrastructure.OrderContext context) =>
            throw new InvalidOperationException();

        internal static void Register(IServiceCollection services) =>
            services.AddOptions<OrderSettings>().BindConfiguration("Orders");
    }

    internal sealed class OrderSettings;
}

namespace Sample.Web.Domain
{
    internal sealed record Code(string Value)
    {
        public static implicit operator string(Code code) => code.Value;

        public static implicit operator Code(string value) => new(value);
    }
}

namespace Sample.Web.Features.Orders
{
    internal sealed class BadCommandHandler(IServiceProvider services)
    {
        private readonly IServiceProvider _provider = services;

        public Task Execute() => Task.CompletedTask;

        public async void Save() => await Task.Yield();

        public DateTime Date { get; set; }

        public object? Find() => services.GetService(typeof(Components.Page));

        public Infrastructure.Order? Order { get; set; }

        public ErrorOr.Error Reject() => ErrorOr.Error.Validation("Invalid", "Invalid");

        public static readonly ErrorOr.Error Invalid = ErrorOr.Error.Validation(
            "Invalid",
            "Invalid"
        );

        public static object Connection(Infrastructure.OrderContext context) =>
            Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions.GetDbConnection(
                context.Database
            );
    }
}

namespace Sample.Web.Components
{
    [Microsoft.AspNetCore.Components.Route("/")]
    internal sealed class Page
    {
        internal Infrastructure.OrderContext? Context { get; set; }
    }
}

namespace Sample.Web.Domain
{
    internal sealed class Mutable
    {
        public TimeProvider? Clock { get; set; }
    }
}

namespace Sample.Web.Features.Orders
{
    internal sealed class MisplacedHelper
    {
        private static int Read() => 1;

        public static int Calculate() => Read();
    }
}

namespace Sample.Web.Features.Orders.GetOrder
{
    internal sealed class InjectedLoggerEndpoint : Endpoint<int>
    {
        private readonly ILogger<InjectedLoggerEndpoint> _logger;

        public InjectedLoggerEndpoint(ILogger<InjectedLoggerEndpoint> logger)
        {
            _logger = logger;
        }

        internal void Log() => _logger.LogInformation("Read order");
    }
}
