using Contracts;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using OrderService.Infrastructure.Messaging.Consumers;
using OrderService.Domain.Entities;
using OrderService.Infrastructure.Persistence;
using Polly;
using Polly.Extensions.Http;
using Serilog;
using Serilog.Enrichers.Span;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, loggerConfiguration) =>
{
    var seqUrl = context.Configuration["Seq:ServerUrl"] ?? "http://seq:5341";
    loggerConfiguration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .Enrich.WithSpan()
        .WriteTo.Console()
        .WriteTo.Seq(seqUrl);
});

builder.Services.AddOpenTelemetry()
    .ConfigureResource(r => r.AddService(serviceName: "order-service"))
    .WithTracing(tracing =>
    {
        tracing
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation()
            .AddOtlpExporter(o =>
            {
                var endpoint = builder.Configuration["Otlp:Endpoint"] ?? "http://otel-collector:4317";
                o.Endpoint = new Uri(endpoint);
            });
    });

var dbConnectionString = builder.Configuration.GetConnectionString("Db")
    ?? throw new InvalidOperationException("Missing connection string: ConnectionStrings:Db");

builder.Services.AddDbContext<OrderDbContext>(options =>
    options.UseNpgsql(dbConnectionString));

builder.Services.AddHealthChecks()
    .AddNpgSql(dbConnectionString);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddMassTransit(x =>
{
    x.SetKebabCaseEndpointNameFormatter();

    x.AddConsumer<ProductCreatedConsumer>();
    x.AddConsumer<ProductPriceChangedConsumer>();

    var serviceBusConnectionString = builder.Configuration["ServiceBus:ConnectionString"];
    if (!string.IsNullOrWhiteSpace(serviceBusConnectionString))
    {
        x.UsingAzureServiceBus((context, cfg) =>
        {
            cfg.Host(serviceBusConnectionString);
            cfg.UseMessageRetry(r => r.Interval(3, TimeSpan.FromSeconds(2)));
            cfg.UseCircuitBreaker(cb =>
            {
                cb.TrackingPeriod = TimeSpan.FromMinutes(1);
                cb.TripThreshold = 15;
                cb.ActiveThreshold = 10;
                cb.ResetInterval = TimeSpan.FromMinutes(2);
            });
            cfg.ConfigureEndpoints(context);
        });
    }
    else
    {
        x.UsingRabbitMq((context, cfg) =>
        {
            var host = builder.Configuration["RabbitMq:Host"] ?? "rabbitmq";
            var username = builder.Configuration["RabbitMq:Username"] ?? "guest";
            var password = builder.Configuration["RabbitMq:Password"] ?? "guest";

            cfg.Host(host, "/", h =>
            {
                h.Username(username);
                h.Password(password);
            });

            cfg.UseMessageRetry(r => r.Interval(3, TimeSpan.FromSeconds(2)));
            cfg.UseCircuitBreaker(cb =>
            {
                cb.TrackingPeriod = TimeSpan.FromMinutes(1);
                cb.TripThreshold = 15;
                cb.ActiveThreshold = 10;
                cb.ResetInterval = TimeSpan.FromMinutes(2);
            });
            cfg.ConfigureEndpoints(context);
        });
    }
});

builder.Services.AddHttpClient("products", client =>
    {
        var baseUrl = builder.Configuration["Downstream:ProductsBaseUrl"] ?? "http://product-service:8080";
        client.BaseAddress = new Uri(baseUrl);
        client.Timeout = TimeSpan.FromSeconds(5);
    })
    .AddPolicyHandler(HttpPolicyExtensions
        .HandleTransientHttpError()
        .WaitAndRetryAsync(3, retryAttempt => TimeSpan.FromMilliseconds(200 * retryAttempt)))
    .AddPolicyHandler(HttpPolicyExtensions
        .HandleTransientHttpError()
        .CircuitBreakerAsync(handledEventsAllowedBeforeBreaking: 5, durationOfBreak: TimeSpan.FromSeconds(10)));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
    await db.Database.MigrateAsync();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapGet("/", () => Results.Ok(new { service = "order", status = "ok" }))
    .WithName("OrderRoot")
    .WithOpenApi();

var api = app.MapGroup("/api/orders").WithTags("Orders");

api.MapGet("/", async (OrderDbContext db) =>
    Results.Ok(await db.Orders.AsNoTracking().Select(o => new OrderDto(o.Id, o.UserId, o.Total, o.Status, o.CreatedAtUtc)).ToListAsync()))
    .WithName("ListOrders")
    .WithOpenApi();

api.MapPost("/", async (PlaceOrderRequest request, OrderDbContext db, IPublishEndpoint publisher, IHttpClientFactory httpClientFactory, CancellationToken ct) =>
    {
        var productsClient = httpClientFactory.CreateClient("products");
        using var healthResponse = await productsClient.GetAsync("/health/ready", ct);
        healthResponse.EnsureSuccessStatusCode();

        var orderId = Guid.NewGuid();
        var placedAt = DateTimeOffset.UtcNow;

        var lines = request.Lines
            .Select(l => new MessageContracts.Orders.OrderLine(l.ProductId, l.Quantity, l.UnitPrice))
            .ToList()
            .AsReadOnly();

        var total = lines.Sum(l => l.UnitPrice * l.Quantity);

        var orderEntity = new Order(
            orderId,
            request.UserId,
            request.Lines.Select(l => new OrderLine(Guid.NewGuid(), l.ProductId, l.Quantity, l.UnitPrice)),
            placedAt);

        db.Orders.Add(orderEntity);
        await db.SaveChangesAsync();

        var dto = new OrderDto(orderEntity.Id, orderEntity.UserId, orderEntity.Total, orderEntity.Status, orderEntity.CreatedAtUtc);

        await publisher.Publish(new MessageContracts.Orders.OrderPlaced(orderId, request.UserId, lines, total, placedAt));

        return Results.Created($"/api/orders/{orderId}", dto);
    })
    .WithName("PlaceOrder")
    .WithOpenApi();

api.MapPost("/{id:guid}/pay", async (Guid id, OrderDbContext db, IPublishEndpoint publisher) =>
    {
        var order = await db.Orders.FirstOrDefaultAsync(o => o.Id == id);
        if (order is null) return Results.NotFound();

        order.MarkPaid();
        await db.SaveChangesAsync();

        await publisher.Publish(new MessageContracts.Orders.OrderPaid(id, DateTimeOffset.UtcNow));
        return Results.Ok(new OrderDto(order.Id, order.UserId, order.Total, order.Status, order.CreatedAtUtc));
    })
    .WithName("PayOrder")
    .WithOpenApi();

app.MapHealthChecks("/health/live");
app.MapHealthChecks("/health/ready");

app.Run();

sealed record PlaceOrderRequest(Guid UserId, IReadOnlyList<PlaceOrderLineRequest> Lines);
sealed record PlaceOrderLineRequest(Guid ProductId, int Quantity, decimal UnitPrice);
sealed record OrderDto(Guid OrderId, Guid UserId, decimal Total, string Status, DateTimeOffset CreatedAtUtc);
