using Microsoft.AspNetCore.Mvc;
using ShopIS.Common;
using ShopIS.DTOs;
using ShopIS.Services;

namespace ShopIS.Controllers;

[ApiController]
[Route("api/orders")]
public sealed class OrdersController(OrderService orderService) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<OrderResponse>> Create(CreateOrderRequest request)
    {
        var result = await orderService.CreateAsync(request);
        if (!result.IsSuccess)
        {
            return ToErrorResult(result);
        }

        return StatusCode(StatusCodes.Status201Created, result.Value);
    }

    [HttpPost("lookup")]
    public async Task<ActionResult<OrderResponse>> Lookup(OrderLookupRequest? request)
    {
        var result = await orderService.LookupAsync(request);
        if (!result.IsSuccess)
        {
            return ToErrorResult(result);
        }

        return Ok(result.Value);
    }

    private ActionResult ToErrorResult<T>(ServiceResult<T> result)
    {
        var response = new ErrorResponse(result.ErrorMessage ?? "An error occurred.");

        return result.ErrorType switch
        {
            ServiceErrorType.Validation => BadRequest(response),
            ServiceErrorType.NotFound => NotFound(response),
            ServiceErrorType.Unexpected => StatusCode(StatusCodes.Status500InternalServerError, response),
            _ => BadRequest(response)
        };
    }
}
