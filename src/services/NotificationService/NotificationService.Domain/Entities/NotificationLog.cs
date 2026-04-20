namespace NotificationService.Domain.Entities;

public sealed class NotificationLog
{
    public Guid Id { get; private set; }
    public string Type { get; private set; } = null!;
    public string PayloadJson { get; private set; } = null!;
    public DateTimeOffset CreatedAtUtc { get; private set; }

    private NotificationLog() { }

    public NotificationLog(Guid id, string type, string payloadJson, DateTimeOffset createdAtUtc)
    {
        Id = id;
        Type = type;
        PayloadJson = payloadJson;
        CreatedAtUtc = createdAtUtc;
    }
}

