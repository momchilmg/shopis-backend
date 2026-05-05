using Microsoft.EntityFrameworkCore;
using ShopIS.Common;
using ShopIS.Data;
using ShopIS.DTOs;
using ShopIS.Entities;

namespace ShopIS.Services;

public sealed class CategoryService(AppDbContext dbContext)
{
    public async Task<ServiceResult<CategoryResponse>> CreateAsync(CategoryCreateRequest request)
    {
        var validationResult = ValidateName(request.Name);
        if (validationResult is not null)
        {
            return validationResult;
        }

        var category = new Category
        {
            Name = request.Name!.Trim()
        };

        dbContext.Categories.Add(category);
        await dbContext.SaveChangesAsync();

        return ServiceResult<CategoryResponse>.Success(ToResponse(category));
    }

    public async Task<IReadOnlyList<CategoryResponse>> ListAsync()
    {
        return await dbContext.Categories
            .AsNoTracking()
            .OrderBy(category => category.Id)
            .Select(category => ToResponse(category))
            .ToListAsync();
    }

    public async Task<ServiceResult<CategoryResponse>> GetByIdAsync(int id)
    {
        var idValidationResult = ValidateId(id);
        if (idValidationResult is not null)
        {
            return idValidationResult;
        }

        var category = await dbContext.Categories.FindAsync(id);
        if (category is null)
        {
            return ServiceResult<CategoryResponse>.Failure(
                ServiceErrorType.NotFound,
                "Category not found.");
        }

        return ServiceResult<CategoryResponse>.Success(ToResponse(category));
    }

    public async Task<ServiceResult<CategoryResponse>> UpdateAsync(int id, CategoryUpdateRequest request)
    {
        var idValidationResult = ValidateId(id);
        if (idValidationResult is not null)
        {
            return idValidationResult;
        }

        var nameValidationResult = ValidateName(request.Name);
        if (nameValidationResult is not null)
        {
            return nameValidationResult;
        }

        var category = await dbContext.Categories.FindAsync(id);
        if (category is null)
        {
            return ServiceResult<CategoryResponse>.Failure(
                ServiceErrorType.NotFound,
                "Category not found.");
        }

        category.Name = request.Name!.Trim();
        await dbContext.SaveChangesAsync();

        return ServiceResult<CategoryResponse>.Success(ToResponse(category));
    }

    public async Task<ServiceResult<CategoryResponse>> DeleteAsync(int id)
    {
        var idValidationResult = ValidateId(id);
        if (idValidationResult is not null)
        {
            return idValidationResult;
        }

        var category = await dbContext.Categories.FirstOrDefaultAsync(category => category.Id == id);
        if (category is null)
        {
            return ServiceResult<CategoryResponse>.Failure(
                ServiceErrorType.NotFound,
                "Category not found.");
        }

        var hasProducts = await dbContext.Products.AnyAsync(product => product.CategoryId == id);
        if (hasProducts)
        {
            return ServiceResult<CategoryResponse>.Failure(
                ServiceErrorType.Conflict,
                "Category cannot be deleted because products are associated with it.");
        }

        dbContext.Categories.Remove(category);
        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult<CategoryResponse>.Failure(
                ServiceErrorType.NotFound,
                "Category not found.");
        }
        catch (DbUpdateException)
        {
            var currentlyHasProducts = await dbContext.Products
                .AsNoTracking()
                .AnyAsync(product => product.CategoryId == id);

            if (currentlyHasProducts)
            {
                return ServiceResult<CategoryResponse>.Failure(
                    ServiceErrorType.Conflict,
                    "Category cannot be deleted because products are associated with it.");
            }

            var categoryStillExists = await dbContext.Categories
                .AsNoTracking()
                .AnyAsync(category => category.Id == id);

            if (!categoryStillExists)
            {
                return ServiceResult<CategoryResponse>.Failure(
                    ServiceErrorType.NotFound,
                    "Category not found.");
            }

            throw;
        }

        return ServiceResult<CategoryResponse>.Success(ToResponse(category));
    }

    private static ServiceResult<CategoryResponse>? ValidateId(int id)
    {
        return id <= 0
            ? ServiceResult<CategoryResponse>.Failure(
                ServiceErrorType.Validation,
                "Category id must be greater than 0.")
            : null;
    }

    private static ServiceResult<CategoryResponse>? ValidateName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return ServiceResult<CategoryResponse>.Failure(
                ServiceErrorType.Validation,
                "Category name is required.");
        }

        return name.Trim().Length > Category.NameMaxLength
            ? ServiceResult<CategoryResponse>.Failure(
                ServiceErrorType.Validation,
                "Category name must be 100 characters or fewer.")
            : null;
    }

    private static CategoryResponse ToResponse(Category category) =>
        new(category.Id, category.Name);
}
