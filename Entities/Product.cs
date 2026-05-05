namespace ShopIS.Entities;

public sealed class Product
{
    public const int NameMaxLength = 150;
    public const int DescriptionMaxLength = 1000;

    public int Id { get; set; }

    public required string Name { get; set; }

    public required string Description { get; set; }

    public decimal Price { get; set; }

    public int StockQuantity { get; set; }

    public int CategoryId { get; set; }

    public Category Category { get; set; } = null!;

    public bool IsDeleted { get; set; }

    public DateTime? DeletedAtUtc { get; set; }
}
