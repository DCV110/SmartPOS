using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartPOS.Repositories;

namespace SmartPOS.Controllers;

[Authorize(Roles = "Admin")]
public class InventoryAlertsController : Controller
{
    private readonly IUnitOfWork _unitOfWork;
    private const int DefaultThreshold = 10;

    public InventoryAlertsController(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IActionResult> Index(int? threshold)
    {
        var th = threshold ?? DefaultThreshold;
        ViewBag.Threshold = th;

        var products = await _unitOfWork.Products.GetAllAsync();

        // Products grouped by severity
        var outOfStock = products.Where(p => p.StockQuantity == 0).OrderBy(p => p.Name).ToList();
        var critical = products.Where(p => p.StockQuantity > 0 && p.StockQuantity <= 3).OrderBy(p => p.StockQuantity).ToList();
        var low = products.Where(p => p.StockQuantity > 3 && p.StockQuantity <= th).OrderBy(p => p.StockQuantity).ToList();

        ViewBag.OutOfStock = outOfStock;
        ViewBag.Critical = critical;
        ViewBag.Low = low;
        ViewBag.TotalAlerts = outOfStock.Count + critical.Count + low.Count;

        // Load categories for display
        var categories = await _unitOfWork.Categories.GetAllAsync();
        ViewBag.Categories = categories.ToDictionary(c => c.Id, c => c.Name);

        return View();
    }

    // ---- API: Get low stock alerts for toast notifications ----
    [HttpGet]
    [Authorize(Roles = "Admin,Staff")]
    public async Task<IActionResult> GetAlerts()
    {
        var products = await _unitOfWork.Products.GetAllAsync();
        var outOfStock = products.Count(p => p.StockQuantity == 0);
        var critical = products.Count(p => p.StockQuantity > 0 && p.StockQuantity <= 3);
        var low = products.Count(p => p.StockQuantity > 3 && p.StockQuantity <= DefaultThreshold);

        var alertProducts = products
            .Where(p => p.StockQuantity <= DefaultThreshold)
            .OrderBy(p => p.StockQuantity)
            .Take(5)
            .Select(p => new { p.Name, p.StockQuantity })
            .ToList();

        return Json(new
        {
            outOfStock,
            critical,
            low,
            total = outOfStock + critical + low,
            topAlerts = alertProducts
        });
    }
}
