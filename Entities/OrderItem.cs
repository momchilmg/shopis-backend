namespace ShopIS.Entities;

public sealed class OrderItem
{
    public const int ProductNameSnapshotMaxLength = Product.NameMaxLength;

    public int Id { get; set; }

    public int OrderId { get; set; }

    public Order Order { get; set; } = null!;

    public int ProductId { get; set; }

    public Product Product { get; set; } = null!;

    public required string ProductNameSnapshot { get; set; }

    public decimal UnitPriceSnapshot { get; set; }

    public int Quantity { get; set; }

    public decimal LineTotalSnapshot { get; set; }
}
