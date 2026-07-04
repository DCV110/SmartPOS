using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using SmartPOS.Repositories;

namespace SmartPOS.Filters;

/// <summary>
/// Action filter that loads low stock count into ViewBag for sidebar badge display.
/// </summary>
public class LowStockCountFilter : IAsyncActionFilter
{
    private readonly IUnitOfWork _unitOfWork;
    private const int LowStockThreshold = 10;

    public LowStockCountFilter(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var result = await next();

        // Only set for View results (not JSON, redirects, etc.)
        if (result.Result is ViewResult viewResult)
        {
            var controller = context.Controller as Controller;
            if (controller != null)
            {
                var products = await _unitOfWork.Products.GetAllAsync();
                var lowStockCount = products.Count(p => p.StockQuantity <= LowStockThreshold);
                controller.ViewBag.LowStockCount = lowStockCount;
            }
        }
    }
}
