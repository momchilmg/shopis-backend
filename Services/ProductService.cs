using Microsoft.EntityFrameworkCore;
using ShopIS.Common;
using ShopIS.Data;
using ShopIS.DTOs;
using ShopIS.Entities;

namespace ShopIS.Services;

public sealed class ProductService(AppDbContext dbContext)
{
    private const decimal MinimumPrice = 0.01m;
    private const decimal MaximumPrice = 9999999999999999.99m;
    private const int DefaultPage = 1;
    private const int DefaultPageSize = 10;
    private const int MaximumPageSize = 100;

    public async Task<ServiceResult<ProductResponse>> CreateAsync(ProductCreateRequest request)
    {
        var validationResult = await ValidateRequestAsync(
            request.Name,
            request.Description,
            request.Price,
            request.StockQuantity,
            request.CategoryId);

        if (validationResult is not null)
        {
            return validationResult;
        }

        var product = new Product
        {
            Name = request.Name!.Trim(),
            Description = request.Description!.Trim(),
            Price = request.Price!.Value,
            StockQuantity = request.StockQuantity!.Value,
            CategoryId = request.CategoryId!.Value
        };

        dbContext.Products.Add(product);
        await dbContext.SaveChangesAsync();

        return ServiceResult<ProductResponse>.Success(ToResponse(product));
    }

    public async Task<ServiceResult<ProductResponse>> GetByIdAsync(int id)
    {
        var idValidationResult = ValidateId(id);
        if (idValidationResult is not null)
        {
            return idValidationResult;
        }

        var product = await dbContext.Products
            .AsNoTracking()
            .Where(product => product.IsDeleted == false)
            .FirstOrDefaultAsync(product => product.Id == id);
        if (product is null)
        {
            return ServiceResult<ProductResponse>.Failure(
                ServiceErrorType.NotFound,
                "Product not found.");
        }

        return ServiceResult<ProductResponse>.Success(ToResponse(product));
    }

    public async Task<ServiceResult<ProductResponse>> UpdateAsync(int id, ProductUpdateRequest request)
    {
        var idValidationResult = ValidateId(id);
        if (idValidationResult is not null)
        {
            return idValidationResult;
        }

        var validationResult = await ValidateRequestAsync(
            request.Name,
            request.Description,
            request.Price,
            request.StockQuantity,
            request.CategoryId);

        if (validationResult is not null)
        {
            return validationResult;
        }

        var product = await dbContext.Products
            .Where(product => product.IsDeleted == false)
            .FirstOrDefaultAsync(product => product.Id == id);
        if (product is null)
        {
            return ServiceResult<ProductResponse>.Failure(
                ServiceErrorType.NotFound,
                "Product not found.");
        }

        product.Name = request.Name!.Trim();
        product.Description = request.Description!.Trim();
        product.Price = request.Price!.Value;
        product.StockQuantity = request.StockQuantity!.Value;
        product.CategoryId = request.CategoryId!.Value;

        await dbContext.SaveChangesAsync();

        return ServiceResult<ProductResponse>.Success(ToResponse(product));
    }

    public async Task<ServiceResult<PaginatedResponse<ProductResponse>>> ListAsync(int? page, int? pageSize)
    {
        var resolvedPagination = ValidatePagination(page, pageSize);
        if (!resolvedPagination.IsSuccess)
        {
            return ServiceResult<PaginatedResponse<ProductResponse>>.Failure(
                resolvedPagination.ErrorType!.Value,
                resolvedPagination.ErrorMessage!);
        }

        var query = dbContext.Products
            .AsNoTracking()
            .Where(product => product.IsDeleted == false)
            .OrderBy(product => product.Id);

        return ServiceResult<PaginatedResponse<ProductResponse>>.Success(
            await PaginateAsync(query, resolvedPagination.Value!.Page, resolvedPagination.Value.PageSize));
    }

    public async Task<ServiceResult<PaginatedResponse<ProductResponse>>> ListByCategoryAsync(
        int categoryId,
        int? page,
        int? pageSize)
    {
        if (categoryId <= 0)
        {
            return ServiceResult<PaginatedResponse<ProductResponse>>.Failure(
                ServiceErrorType.Validation,
                "Category id must be greater than 0.");
        }

        var resolvedPagination = ValidatePagination(page, pageSize);
        if (!resolvedPagination.IsSuccess)
        {
            return ServiceResult<PaginatedResponse<ProductResponse>>.Failure(
                resolvedPagination.ErrorType!.Value,
                resolvedPagination.ErrorMessage!);
        }

        var categoryExists = await dbContext.Categories.AnyAsync(category => category.Id == categoryId);
        if (!categoryExists)
        {
            return ServiceResult<PaginatedResponse<ProductResponse>>.Failure(
                ServiceErrorType.NotFound,
                "Category not found.");
        }

        var query = dbContext.Products
            .AsNoTracking()
            .Where(product => product.IsDeleted == false)
            .Where(product => product.CategoryId == categoryId)
            .OrderBy(product => product.Id);

        return ServiceResult<PaginatedResponse<ProductResponse>>.Success(
            await PaginateAsync(query, resolvedPagination.Value!.Page, resolvedPagination.Value.PageSize));
    }

    public async Task<ServiceResult<ProductResponse>> SoftDeleteAsync(int id)
    {
        var idValidationResult = ValidateId(id);
        if (idValidationResult is not null)
        {
            return idValidationResult;
        }

        var product = await dbContext.Products
            .Where(product => product.IsDeleted == false)
            .FirstOrDefaultAsync(product => product.Id == id);

        if (product is null)
        {
            return ServiceResult<ProductResponse>.Failure(
                ServiceErrorType.NotFound,
                "Product not found.");
        }

        product.IsDeleted = true;
        product.DeletedAtUtc = DateTime.UtcNow;
        await dbContext.SaveChangesAsync();

        return ServiceResult<ProductResponse>.Success(ToResponse(product));
    }

    private async Task<ServiceResult<ProductResponse>?> ValidateRequestAsync(
        string? name,
        string? description,
        decimal? price,
        int? stockQuantity,
        int? categoryId)
    {
        var nameValidationResult = ValidateName(name);
        if (nameValidationResult is not null)
        {
            return nameValidationResult;
        }

        var descriptionValidationResult = ValidateDescription(description);
        if (descriptionValidationResult is not null)
        {
            return descriptionValidationResult;
        }

        var priceValidationResult = ValidatePrice(price);
        if (priceValidationResult is not null)
        {
            return priceValidationResult;
        }

        if (stockQuantity is null || stockQuantity < 0)
        {
            return ServiceResult<ProductResponse>.Failure(
                ServiceErrorType.Validation,
                "Product stock quantity must be greater than or equal to 0.");
        }

        if (categoryId is null || categoryId <= 0)
        {
            return ServiceResult<ProductResponse>.Failure(
                ServiceErrorType.Validation,
                "Category id must be greater than 0.");
        }

        var categoryExists = await dbContext.Categories.AnyAsync(category => category.Id == categoryId.Value);
        if (!categoryExists)
        {
            return ServiceResult<ProductResponse>.Failure(
                ServiceErrorType.NotFound,
                "Category not found.");
        }

        return null;
    }

    private static ServiceResult<ProductResponse>? ValidateId(int id)
    {
        return id <= 0
            ? ServiceResult<ProductResponse>.Failure(
                ServiceErrorType.Validation,
                "Product id must be greater than 0.")
            : null;
    }

    private static ServiceResult<ProductResponse>? ValidateName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return ServiceResult<ProductResponse>.Failure(
                ServiceErrorType.Validation,
                "Product name is required.");
        }

        return name.Trim().Length > Product.NameMaxLength
            ? ServiceResult<ProductResponse>.Failure(
                ServiceErrorType.Validation,
                $"Product name must be {Product.NameMaxLength} characters or fewer.")
            : null;
    }

    private static ServiceResult<ProductResponse>? ValidateDescription(string? description)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            return ServiceResult<ProductResponse>.Failure(
                ServiceErrorType.Validation,
                "Product description is required.");
        }

        return description.Trim().Length > Product.DescriptionMaxLength
            ? ServiceResult<ProductResponse>.Failure(
                ServiceErrorType.Validation,
                "Product description must be 1000 characters or fewer.")
            : null;
    }

    private static ServiceResult<ProductResponse>? ValidatePrice(decimal? price)
    {
        if (price is null || price < MinimumPrice)
        {
            return ServiceResult<ProductResponse>.Failure(
                ServiceErrorType.Validation,
                "Product price must be at least 0.01.");
        }

        if (decimal.Round(price.Value, 2) != price.Value)
        {
            return ServiceResult<ProductResponse>.Failure(
                ServiceErrorType.Validation,
                "Product price must have no more than 2 decimal places.");
        }

        return price > MaximumPrice
            ? ServiceResult<ProductResponse>.Failure(
                ServiceErrorType.Validation,
                "Product price must be 9999999999999999.99 or less.")
            : null;
    }

    private static ProductResponse ToResponse(Product product) =>
        new(
            product.Id,
            product.Name,
            product.Description,
            product.Price,
            product.StockQuantity,
            product.CategoryId);

    private static ServiceResult<(int Page, int PageSize)> ValidatePagination(int? page, int? pageSize)
    {
        var resolvedPage = page ?? DefaultPage;
        var resolvedPageSize = pageSize ?? DefaultPageSize;

        if (resolvedPage < 1)
        {
            return ServiceResult<(int Page, int PageSize)>.Failure(
                ServiceErrorType.Validation,
                "Page must be greater than or equal to 1.");
        }

        if (resolvedPageSize < 1 || resolvedPageSize > MaximumPageSize)
        {
            return ServiceResult<(int Page, int PageSize)>.Failure(
                ServiceErrorType.Validation,
                "Page size must be between 1 and 100.");
        }

        return ServiceResult<(int Page, int PageSize)>.Success((resolvedPage, resolvedPageSize));
    }

    private static async Task<PaginatedResponse<ProductResponse>> PaginateAsync(
        IQueryable<Product> query,
        int page,
        int pageSize)
    {
        var totalCount = await query.CountAsync();
        var totalPages = totalCount == 0
            ? 0
            : (int)Math.Ceiling(totalCount / (double)pageSize);

        if (page > totalPages)
        {
            return new PaginatedResponse<ProductResponse>(
                [],
                page,
                pageSize,
                totalCount,
                totalPages);
        }

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(product => ToResponse(product))
            .ToListAsync();

        return new PaginatedResponse<ProductResponse>(
            items,
            page,
            pageSize,
            totalCount,
            totalPages);
    }
}
