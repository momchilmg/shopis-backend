namespace ShopIS.DTOs;

public sealed record CreateOrderRequest(
    string? CustomerName,
    string? CustomerEmail,
    string? CustomerPhone,
    string? ShippingAddress,
    IReadOnlyList<CreateOrderItemRequest?>? Items);
