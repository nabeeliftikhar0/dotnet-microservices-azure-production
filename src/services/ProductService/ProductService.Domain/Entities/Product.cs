namespace ProductService.Domain.Entities;

public sealed class Product
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = null!;
    public decimal Price { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    private Product() { }

    public Product(Guid id, string name, decimal price, DateTimeOffset createdAtUtc)
    {
        Id = id;
        Name = name;
        Price = price;
        CreatedAtUtc = createdAtUtc;
    }

    public void ChangePrice(decimal newPrice)
    {
        Price = newPrice;
    }
}

