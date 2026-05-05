namespace ShopIS.DTOs;

public sealed record OrderLookupRequest(string? OrderNumber, string? CustomerEmail);
