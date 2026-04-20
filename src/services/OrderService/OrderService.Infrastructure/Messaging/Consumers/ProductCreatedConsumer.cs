using Contracts;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace OrderService.Infrastructure.Messaging.Consumers;

public sealed class ProductCreatedConsumer : IConsumer<MessageContracts.Products.ProductCreated>
{
    private readonly ILogger<ProductCreatedConsumer> _logger;

    public ProductCreatedConsumer(ILogger<ProductCreatedConsumer> logger)
    {
        _logger = logger;
    }

    public Task Consume(ConsumeContext<MessageContracts.Products.ProductCreated> context)
    {
        _logger.LogInformation(
            "Consumed ProductCreated: {ProductId} {Name} {Price}",
            context.Message.ProductId,
            context.Message.Name,
            context.Message.Price);

        return Task.CompletedTask;
    }
}

