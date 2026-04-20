using Contracts;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace NotificationService.Infrastructure.Messaging.Consumers;

public sealed class UserRegisteredConsumer : IConsumer<MessageContracts.Identity.UserRegistered>
{
    private readonly ILogger<UserRegisteredConsumer> _logger;

    public UserRegisteredConsumer(ILogger<UserRegisteredConsumer> logger)
    {
        _logger = logger;
    }

    public Task Consume(ConsumeContext<MessageContracts.Identity.UserRegistered> context)
    {
        _logger.LogInformation(
            "Notification: UserRegistered {UserId} {Email}",
            context.Message.UserId,
            context.Message.Email);

        return Task.CompletedTask;
    }
}

