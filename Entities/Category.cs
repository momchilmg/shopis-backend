namespace ShopIS.Entities;

public sealed class Category
{
    public const int NameMaxLength = 100;

    public int Id { get; set; }

    public required string Name { get; set; }
}
