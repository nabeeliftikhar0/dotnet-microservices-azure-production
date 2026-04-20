namespace Contracts;

public static class MessageContracts
{
    public static class Identity
    {
        public sealed record UserRegistered(Guid UserId, string Email, DateTimeOffset RegisteredAtUtc);
    }

    public static class Products
    {
        public sealed record ProductCreated(Guid ProductId, string Name, decimal Price, DateTimeOffset CreatedAtUtc);
        public sealed record ProductPriceChanged(Guid ProductId, decimal OldPrice, decimal NewPrice, DateTimeOffset ChangedAtUtc);
    }

    public static class Orders
    {
        public sealed record OrderPlaced(Guid OrderId, Guid UserId, IReadOnlyList<OrderLine> Lines, decimal Total, DateTimeOffset PlacedAtUtc);
        public sealed record OrderCancelled(Guid OrderId, string Reason, DateTimeOffset CancelledAtUtc);
        public sealed record OrderPaid(Guid OrderId, DateTimeOffset PaidAtUtc);

        public sealed record OrderLine(Guid ProductId, int Quantity, decimal UnitPrice);
    }
}
