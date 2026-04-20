using Contracts;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using ProductService.Domain.Entities;
using ProductService.Infrastructure.Persistence;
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
    .ConfigureResource(r => r.AddService(serviceName: "product-service"))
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

builder.Services.AddDbContext<ProductDbContext>(options =>
    options.UseNpgsql(dbConnectionString));

builder.Services.AddHealthChecks()
    .AddNpgSql(dbConnectionString);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddMassTransit(x =>
{
    x.SetKebabCaseEndpointNameFormatter();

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

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ProductDbContext>();
    await db.Database.MigrateAsync();

    if (!await db.Products.AnyAsync())
    {
        db.Products.AddRange(
            new Product(Guid.NewGuid(), "Laptop", 1499.00m, DateTimeOffset.UtcNow),
            new Product(Guid.NewGuid(), "Headphones", 199.99m, DateTimeOffset.UtcNow),
            new Product(Guid.NewGuid(), "Keyboard", 129.00m, DateTimeOffset.UtcNow));
        await db.SaveChangesAsync();
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapGet("/", () => Results.Ok(new { service = "product", status = "ok" }))
    .WithName("ProductRoot")
    .WithOpenApi();

var api = app.MapGroup("/api/products").WithTags("Products");

api.MapGet("/", async (ProductDbContext db) =>
    Results.Ok(await db.Products.AsNoTracking().Select(p => new ProductDto(p.Id, p.Name, p.Price)).ToListAsync()))
    .WithName("ListProducts")
    .WithOpenApi();

api.MapPost("/", async (CreateProductRequest request, ProductDbContext db, IPublishEndpoint publisher) =>
    {
        var product = new Product(Guid.NewGuid(), request.Name, request.Price, DateTimeOffset.UtcNow);
        db.Products.Add(product);
        await db.SaveChangesAsync();

        await publisher.Publish(new MessageContracts.Products.ProductCreated(
            product.Id,
            product.Name,
            product.Price,
            product.CreatedAtUtc));

        return Results.Created($"/api/products/{product.Id}", new ProductDto(product.Id, product.Name, product.Price));
    })
    .WithName("CreateProduct")
    .WithOpenApi();

api.MapPut("/{id:guid}/price", async (Guid id, ChangePriceRequest request, ProductDbContext db, IPublishEndpoint publisher) =>
    {
        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == id);
        if (product is null) return Results.NotFound();

        var oldPrice = product.Price;
        product.ChangePrice(request.NewPrice);
        await db.SaveChangesAsync();

        await publisher.Publish(new MessageContracts.Products.ProductPriceChanged(
            id,
            oldPrice,
            request.NewPrice,
            DateTimeOffset.UtcNow));

        return Results.Ok(new ProductDto(product.Id, product.Name, product.Price));
    })
    .WithName("ChangeProductPrice")
    .WithOpenApi();

app.MapHealthChecks("/health/live");
app.MapHealthChecks("/health/ready");

app.Run();

sealed record CreateProductRequest(string Name, decimal Price);
sealed record ChangePriceRequest(decimal NewPrice);
sealed record ProductDto(Guid Id, string Name, decimal Price);
