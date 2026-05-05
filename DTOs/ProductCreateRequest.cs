namespace ShopIS.DTOs;

public sealed record ProductCreateRequest(
    string? Name,
    string? Description,
    decimal? Price,
    int? StockQuantity,
    int? CategoryId);
