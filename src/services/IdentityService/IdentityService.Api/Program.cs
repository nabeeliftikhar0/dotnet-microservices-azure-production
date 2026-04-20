using Contracts;
using MassTransit;
using IdentityService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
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
    .ConfigureResource(r => r.AddService(serviceName: "identity-service"))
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

builder.Services.AddDbContext<IdentityDbContext>(options =>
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
    var db = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
    await db.Database.MigrateAsync();

    if (!await db.Users.AnyAsync())
    {
        db.Users.Add(new IdentityService.Domain.Entities.User(
            Guid.NewGuid(),
            "demo@example.com",
            BCrypt.Net.BCrypt.HashPassword("Password123!"),
            DateTimeOffset.UtcNow));
        await db.SaveChangesAsync();
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapGet("/", () => Results.Ok(new { service = "identity", status = "ok" }))
    .WithName("IdentityRoot")
    .WithOpenApi();

var auth = app.MapGroup("/api/auth").WithTags("Auth");

auth.MapPost("/register", async (RegisterRequest request, IdentityDbContext db, IPublishEndpoint publisher) =>
    {
        var normalized = request.Email.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(u => u.Email == normalized))
        {
            return Results.Conflict(new { message = "Email already registered." });
        }

        var user = new IdentityService.Domain.Entities.User(
            Guid.NewGuid(),
            normalized,
            BCrypt.Net.BCrypt.HashPassword(request.Password),
            DateTimeOffset.UtcNow);

        db.Users.Add(user);
        await db.SaveChangesAsync();

        await publisher.Publish(new MessageContracts.Identity.UserRegistered(user.Id, user.Email, user.CreatedAtUtc));
        return Results.Ok(new { userId = user.Id });
    })
    .WithName("Register")
    .WithOpenApi();

app.MapHealthChecks("/health/live");
app.MapHealthChecks("/health/ready");

app.Run();

sealed record RegisterRequest(string Email, string Password);
