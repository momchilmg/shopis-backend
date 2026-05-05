namespace ShopIS.DTOs;

public sealed record OrderItemResponse(
    int Id,
    int ProductId,
    string ProductNameSnapshot,
    decimal UnitPriceSnapshot,
    int Quantity,
    decimal LineTotalSnapshot);
