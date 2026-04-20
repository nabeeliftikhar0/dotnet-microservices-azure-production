using Contracts;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace NotificationService.Infrastructure.Messaging.Consumers;

public sealed class OrderPlacedConsumer : IConsumer<MessageContracts.Orders.OrderPlaced>
{
    private readonly ILogger<OrderPlacedConsumer> _logger;

    public OrderPlacedConsumer(ILogger<OrderPlacedConsumer> logger)
    {
        _logger = logger;
    }

    public Task Consume(ConsumeContext<MessageContracts.Orders.OrderPlaced> context)
    {
        _logger.LogInformation(
            "Notification: OrderPlaced {OrderId} for {UserId} total {Total}",
            context.Message.OrderId,
            context.Message.UserId,
            context.Message.Total);

        return Task.CompletedTask;
    }
}

public sealed class OrderCancelledConsumer : IConsumer<MessageContracts.Orders.OrderCancelled>
{
    private readonly ILogger<OrderCancelledConsumer> _logger;

    public OrderCancelledConsumer(ILogger<OrderCancelledConsumer> logger)
    {
        _logger = logger;
    }

    public Task Consume(ConsumeContext<MessageContracts.Orders.OrderCancelled> context)
    {
        _logger.LogInformation(
            "Notification: OrderCancelled {OrderId} reason {Reason}",
            context.Message.OrderId,
            context.Message.Reason);

        return Task.CompletedTask;
    }
}

public sealed class OrderPaidConsumer : IConsumer<MessageContracts.Orders.OrderPaid>
{
    private readonly ILogger<OrderPaidConsumer> _logger;

    public OrderPaidConsumer(ILogger<OrderPaidConsumer> logger)
    {
        _logger = logger;
    }

    public Task Consume(ConsumeContext<MessageContracts.Orders.OrderPaid> context)
    {
        _logger.LogInformation("Notification: OrderPaid {OrderId}", context.Message.OrderId);
        return Task.CompletedTask;
    }
}

