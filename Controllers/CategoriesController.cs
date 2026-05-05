using Microsoft.AspNetCore.Mvc;
using ShopIS.Common;
using ShopIS.DTOs;
using ShopIS.Services;

namespace ShopIS.Controllers;

[ApiController]
[Route("api/categories")]
public sealed class CategoriesController(
    CategoryService categoryService,
    ProductService productService) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<CategoryResponse>> Create(CategoryCreateRequest request)
    {
        var result = await categoryService.CreateAsync(request);
        if (!result.IsSuccess)
        {
            return ToErrorResult(result);
        }

        return CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value);
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CategoryResponse>>> List()
    {
        var categories = await categoryService.ListAsync();
        return Ok(categories);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CategoryResponse>> GetById(int id)
    {
        var result = await categoryService.GetByIdAsync(id);
        if (!result.IsSuccess)
        {
            return ToErrorResult(result);
        }

        return Ok(result.Value);
    }

    [HttpGet("{categoryId:int}/products")]
    public async Task<ActionResult<PaginatedResponse<ProductResponse>>> ListProducts(
        int categoryId,
        [FromQuery] int? page,
        [FromQuery] int? pageSize)
    {
        var result = await productService.ListByCategoryAsync(categoryId, page, pageSize);
        if (!result.IsSuccess)
        {
            return ToErrorResult(result);
        }

        return Ok(result.Value);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<CategoryResponse>> Update(int id, CategoryUpdateRequest request)
    {
        var result = await categoryService.UpdateAsync(id, request);
        if (!result.IsSuccess)
        {
            return ToErrorResult(result);
        }

        return Ok(result.Value);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await categoryService.DeleteAsync(id);
        if (!result.IsSuccess)
        {
            return ToErrorResult(result);
        }

        return NoContent();
    }

    private ActionResult ToErrorResult<T>(ServiceResult<T> result)
    {
        var response = new ErrorResponse(result.ErrorMessage ?? "An error occurred.");

        return result.ErrorType switch
        {
            ServiceErrorType.Validation => BadRequest(response),
            ServiceErrorType.NotFound => NotFound(response),
            ServiceErrorType.Conflict => Conflict(response),
            _ => BadRequest(response)
        };
    }
}
