using Microsoft.AspNetCore.Mvc;
using ShopIS.Common;
using ShopIS.DTOs;
using ShopIS.Services;

namespace ShopIS.Controllers;

[ApiController]
[Route("api/products")]
public sealed class ProductsController(ProductService productService) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<ProductResponse>> Create(ProductCreateRequest request)
    {
        var result = await productService.CreateAsync(request);
        if (!result.IsSuccess)
        {
            return ToErrorResult(result);
        }

        return CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value);
    }

    [HttpGet]
    public async Task<ActionResult<PaginatedResponse<ProductResponse>>> List(
        [FromQuery] int? page,
        [FromQuery] int? pageSize)
    {
        var result = await productService.ListAsync(page, pageSize);
        if (!result.IsSuccess)
        {
            return ToErrorResult(result);
        }

        return Ok(result.Value);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProductResponse>> GetById(int id)
    {
        var result = await productService.GetByIdAsync(id);
        if (!result.IsSuccess)
        {
            return ToErrorResult(result);
        }

        return Ok(result.Value);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ProductResponse>> Update(int id, ProductUpdateRequest request)
    {
        var result = await productService.UpdateAsync(id, request);
        if (!result.IsSuccess)
        {
            return ToErrorResult(result);
        }

        return Ok(result.Value);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await productService.SoftDeleteAsync(id);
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
            _ => BadRequest(response)
        };
    }
}
