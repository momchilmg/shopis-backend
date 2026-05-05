using System.Net.Mail;
using Microsoft.EntityFrameworkCore;
using ShopIS.Common;
using ShopIS.Data;
using ShopIS.DTOs;
using ShopIS.Entities;

namespace ShopIS.Services;

public sealed class OrderService(AppDbContext dbContext)
{
    public async Task<ServiceResult<OrderResponse>> LookupAsync(OrderLookupRequest? request)
    {
        if (request is null)
        {
            return ServiceResult<OrderResponse>.Failure(
                ServiceErrorType.Validation,
                "Lookup request is required.");
        }

        var validationResult = ValidateLookupRequest(request);
        if (validationResult is not null)
        {
            return validationResult;
        }

        var normalizedEmail = request.CustomerEmail!.Trim().ToLowerInvariant();
        var orderNumber = request.OrderNumber!.Trim().ToUpperInvariant();

        var order = await QueryOrdersWithOrderItems()
            .FirstOrDefaultAsync(order =>
                order.OrderNumber == orderNumber &&
                order.CustomerEmail == normalizedEmail);

        return order is null
            ? ServiceResult<OrderResponse>.Failure(ServiceErrorType.NotFound, "Order not found.")
            : ServiceResult<OrderResponse>.Success(ToResponse(order));
    }

    public async Task<ServiceResult<OrderResponse>> CreateAsync(CreateOrderRequest request)
    {
        var shapeValidationResult = ValidateRequestShape(request);
        if (shapeValidationResult is not null)
        {
            return shapeValidationResult;
        }

        var requestedItems = request.Items!.Select(item => item!).ToList();
        var requestedProductIds = requestedItems.Select(item => item.ProductId!.Value).ToList();

        try
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable);

            var products = await dbContext.Products
                .Where(product => requestedProductIds.Contains(product.Id))
                .ToListAsync();

            var productsById = products.ToDictionary(product => product.Id);

            foreach (var item in requestedItems)
            {
                var productId = item.ProductId!.Value;
                if (!productsById.TryGetValue(productId, out var product) || product.IsDeleted)
                {
                    return ServiceResult<OrderResponse>.Failure(
                        ServiceErrorType.NotFound,
                        "Product not found.");
                }

                if (item.Quantity!.Value > product.StockQuantity)
                {
                    return ServiceResult<OrderResponse>.Failure(
                        ServiceErrorType.Validation,
                        "Insufficient stock for requested product quantity.");
                }
            }

            var createdAtUtc = DateTime.UtcNow;
            var order = new Order
            {
                OrderNumber = GeneratePendingOrderNumber(),
                CustomerName = request.CustomerName!.Trim(),
                CustomerEmail = request.CustomerEmail!.Trim().ToLowerInvariant(),
                CustomerPhone = request.CustomerPhone!.Trim(),
                ShippingAddress = request.ShippingAddress!.Trim(),
                CreatedAtUtc = createdAtUtc,
                TotalAmount = 0m
            };

            foreach (var item in requestedItems)
            {
                var product = productsById[item.ProductId!.Value];
                var quantity = item.Quantity!.Value;
                var lineTotal = product.Price * quantity;

                product.StockQuantity -= quantity;
                order.TotalAmount += lineTotal;

                order.OrderItems.Add(new OrderItem
                {
                    ProductId = product.Id,
                    ProductNameSnapshot = product.Name,
                    UnitPriceSnapshot = product.Price,
                    Quantity = quantity,
                    LineTotalSnapshot = lineTotal
                });
            }

            dbContext.Orders.Add(order);
            await dbContext.SaveChangesAsync();

            order.OrderNumber = GenerateOrderNumber(createdAtUtc, order.Id);
            await dbContext.SaveChangesAsync();

            await transaction.CommitAsync();

            return ServiceResult<OrderResponse>.Success(ToResponse(order));
        }
        catch (DbUpdateException)
        {
            return CreateUnexpectedFailure();
        }
    }

    private static ServiceResult<OrderResponse>? ValidateRequestShape(CreateOrderRequest request)
    {
        var customerNameResult = ValidateRequiredString(
            request.CustomerName,
            Order.CustomerNameMaxLength,
            "Customer name is required.",
            "Customer name must be 150 characters or fewer.");
        if (customerNameResult is not null)
        {
            return customerNameResult;
        }

        var customerEmailResult = ValidateEmail(request.CustomerEmail);
        if (customerEmailResult is not null)
        {
            return customerEmailResult;
        }

        var customerPhoneResult = ValidateRequiredString(
            request.CustomerPhone,
            Order.CustomerPhoneMaxLength,
            "Customer phone is required.",
            "Customer phone must be 30 characters or fewer.");
        if (customerPhoneResult is not null)
        {
            return customerPhoneResult;
        }

        var shippingAddressResult = ValidateRequiredString(
            request.ShippingAddress,
            Order.ShippingAddressMaxLength,
            "Shipping address is required.",
            "Shipping address must be 500 characters or fewer.");
        if (shippingAddressResult is not null)
        {
            return shippingAddressResult;
        }

        if (request.Items is null || request.Items.Count == 0)
        {
            return ServiceResult<OrderResponse>.Failure(
                ServiceErrorType.Validation,
                "Order must contain at least one item.");
        }

        var productIds = new HashSet<int>();
        foreach (var item in request.Items)
        {
            if (item is null)
            {
                return ServiceResult<OrderResponse>.Failure(
                    ServiceErrorType.Validation,
                    "Order item is required.");
            }

            if (item.ProductId is null || item.ProductId <= 0)
            {
                return ServiceResult<OrderResponse>.Failure(
                    ServiceErrorType.Validation,
                    "Product id must be greater than 0.");
            }

            if (item.Quantity is null || item.Quantity <= 0)
            {
                return ServiceResult<OrderResponse>.Failure(
                    ServiceErrorType.Validation,
                    "Quantity must be greater than 0.");
            }

            if (!productIds.Add(item.ProductId.Value))
            {
                return ServiceResult<OrderResponse>.Failure(
                    ServiceErrorType.Validation,
                    "Duplicate product ids are not allowed.");
            }
        }

        return null;
    }

    private static ServiceResult<OrderResponse>? ValidateRequiredString(
        string? value,
        int maxLength,
        string requiredMessage,
        string maxLengthMessage)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return ServiceResult<OrderResponse>.Failure(ServiceErrorType.Validation, requiredMessage);
        }

        return value.Trim().Length > maxLength
            ? ServiceResult<OrderResponse>.Failure(ServiceErrorType.Validation, maxLengthMessage)
            : null;
    }

    private static ServiceResult<OrderResponse>? ValidateEmail(string? email)
    {
        var requiredResult = ValidateRequiredString(
            email,
            Order.CustomerEmailMaxLength,
            "Customer email is required.",
            "Customer email must be 254 characters or fewer.");
        if (requiredResult is not null)
        {
            return requiredResult;
        }

        try
        {
            _ = new MailAddress(email!.Trim());
        }
        catch (FormatException)
        {
            return ServiceResult<OrderResponse>.Failure(
                ServiceErrorType.Validation,
                "Customer email format is invalid.");
        }

        return null;
    }

    private static ServiceResult<OrderResponse>? ValidateLookupRequest(OrderLookupRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.OrderNumber))
        {
            return ServiceResult<OrderResponse>.Failure(
                ServiceErrorType.Validation,
                "Order number is required.");
        }

        if (request.OrderNumber.Trim().Length > Order.OrderNumberMaxLength)
        {
            return ServiceResult<OrderResponse>.Failure(
                ServiceErrorType.Validation,
                $"Order number must be {Order.OrderNumberMaxLength} characters or fewer.");
        }

        var emailValidationResult = ValidateEmail(request.CustomerEmail);
        if (emailValidationResult is not null)
        {
            return emailValidationResult;
        }

        return null;
    }

    private static OrderResponse ToResponse(Order order) =>
        new(
            order.Id,
            order.OrderNumber,
            order.CustomerName,
            order.CustomerEmail,
            order.CustomerPhone,
            order.ShippingAddress,
            order.CreatedAtUtc,
            order.TotalAmount,
            order.OrderItems
                .OrderBy(item => item.Id)
                .Select(item => new OrderItemResponse(
                    item.Id,
                    item.ProductId,
                    item.ProductNameSnapshot,
                    item.UnitPriceSnapshot,
                    item.Quantity,
                    item.LineTotalSnapshot))
                .ToList());

    private static string GeneratePendingOrderNumber() =>
        $"PENDING-{Guid.NewGuid():N}";

    private static string GenerateOrderNumber(DateTime createdAtUtc, int orderId) =>
        $"ORD-{createdAtUtc:yyyyMMdd}-{orderId:D8}";

    private static ServiceResult<OrderResponse> CreateUnexpectedFailure() =>
        ServiceResult<OrderResponse>.Failure(
            ServiceErrorType.Unexpected,
            "Order could not be created. Please try again later.");

    private IQueryable<Order> QueryOrdersWithOrderItems() =>
        dbContext.Orders
            .AsNoTracking()
            .Include(order => order.OrderItems)
            .AsSplitQuery();
}
