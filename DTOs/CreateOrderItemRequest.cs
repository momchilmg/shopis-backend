namespace ShopIS.DTOs;

public sealed record CreateOrderItemRequest(int? ProductId, int? Quantity);
