namespace ShopIS.DTOs;

public sealed record ProductUpdateRequest(
    string? Name,
    string? Description,
    decimal? Price,
    int? StockQuantity,
    int? CategoryId);
