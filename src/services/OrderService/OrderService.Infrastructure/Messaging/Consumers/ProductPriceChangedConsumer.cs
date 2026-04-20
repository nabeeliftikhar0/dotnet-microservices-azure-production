using Contracts;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace OrderService.Infrastructure.Messaging.Consumers;

public sealed class ProductPriceChangedConsumer : IConsumer<MessageContracts.Products.ProductPriceChanged>
{
    private readonly ILogger<ProductPriceChangedConsumer> _logger;

    public ProductPriceChangedConsumer(ILogger<ProductPriceChangedConsumer> logger)
    {
        _logger = logger;
    }

    public Task Consume(ConsumeContext<MessageContracts.Products.ProductPriceChanged> context)
    {
        _logger.LogInformation(
            "Consumed ProductPriceChanged: {ProductId} {OldPrice} -> {NewPrice}",
            context.Message.ProductId,
            context.Message.OldPrice,
            context.Message.NewPrice);

        return Task.CompletedTask;
    }
}

