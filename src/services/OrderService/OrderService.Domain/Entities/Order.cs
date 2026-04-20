namespace OrderService.Domain.Entities;

public sealed class Order
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public decimal Total { get; private set; }
    public string Status { get; private set; } = null!;
    public DateTimeOffset CreatedAtUtc { get; private set; }

    private readonly List<OrderLine> _lines = new();
    public IReadOnlyCollection<OrderLine> Lines => _lines;

    private Order() { }

    public Order(Guid id, Guid userId, IEnumerable<OrderLine> lines, DateTimeOffset createdAtUtc)
    {
        Id = id;
        UserId = userId;
        CreatedAtUtc = createdAtUtc;
        Status = "Placed";
        _lines.AddRange(lines);
        Total = _lines.Sum(l => l.UnitPrice * l.Quantity);
    }

    public void MarkPaid()
    {
        Status = "Paid";
    }
}

