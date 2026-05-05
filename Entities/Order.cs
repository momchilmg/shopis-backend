namespace ShopIS.Entities;

public sealed class Order
{
    public const int OrderNumberMaxLength = 40;
    public const int CustomerNameMaxLength = 150;
    public const int CustomerEmailMaxLength = 254;
    public const int CustomerPhoneMaxLength = 30;
    public const int ShippingAddressMaxLength = 500;

    public int Id { get; set; }

    public required string OrderNumber { get; set; }

    public required string CustomerName { get; set; }

    public required string CustomerEmail { get; set; }

    public required string CustomerPhone { get; set; }

    public required string ShippingAddress { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public decimal TotalAmount { get; set; }

    public List<OrderItem> OrderItems { get; set; } = [];
}
