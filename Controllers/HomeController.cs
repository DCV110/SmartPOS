using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartPOS.Models;
using SmartPOS.Repositories;
using SmartPOS.Services;

namespace SmartPOS.Controllers;

[Authorize]
public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAnalyticsService _analytics;

    public HomeController(ILogger<HomeController> logger, IUnitOfWork unitOfWork, IAnalyticsService analytics)
    {
        _logger = logger;
        _unitOfWork = unitOfWork;
        _analytics = analytics;
    }

    public async Task<IActionResult> Index()
    {
        var orders = await _unitOfWork.Orders.GetAllAsync();
        var completedOrders = orders.Where(o => o.Status == "Completed").ToList();
        
        var totalRevenue = completedOrders.Sum(o => o.TotalAmount);
        var totalOrders = orders.Count();
        
        var products = await _unitOfWork.Products.GetAllAsync();
        var totalProducts = products.Count();
        
        var customers = await _unitOfWork.Customers.GetAllAsync();
        var totalCustomers = customers.Count();

        // Today's stats
        var today = DateTime.Today;
        var todayOrders = completedOrders.Where(o => o.OrderDate.Date == today).ToList();
        var todayRevenue = todayOrders.Sum(o => o.TotalAmount);
        var todayOrderCount = todayOrders.Count;

        ViewBag.TotalRevenue = totalRevenue;
        ViewBag.TotalOrders = totalOrders;
        ViewBag.TotalProducts = totalProducts;
        ViewBag.TotalCustomers = totalCustomers;
        ViewBag.TodayRevenue = todayRevenue;
        ViewBag.TodayOrders = todayOrderCount;

        // ---- Chart Data: Revenue Last 7 Days ----
        var last7Days = Enumerable.Range(0, 7)
            .Select(i => today.AddDays(-6 + i))
            .ToList();

        var revenueByDay = last7Days.Select(day =>
            completedOrders
                .Where(o => o.OrderDate.Date == day)
                .Sum(o => o.TotalAmount)
        ).ToList();

        ViewBag.ChartLabels = last7Days.Select(d => d.ToString("dd/MM")).ToList();
        ViewBag.ChartData = revenueByDay;

        // ---- Chart Data: Top 5 Products ----
        var allOrderDetails = await _unitOfWork.OrderDetails.GetAllAsync();
        var topProducts = allOrderDetails
            .GroupBy(od => od.ProductId)
            .Select(g => new { ProductId = g.Key, TotalQty = g.Sum(x => x.Quantity), TotalSales = g.Sum(x => x.Quantity * x.UnitPrice) })
            .OrderByDescending(x => x.TotalQty)
            .Take(5)
            .ToList();

        var topProductNames = new List<string>();
        var topProductQties = new List<int>();
        var topProductSales = new List<decimal>();

        foreach (var tp in topProducts)
        {
            var prod = await _unitOfWork.Products.GetByIdAsync(tp.ProductId);
            topProductNames.Add(prod?.Name ?? "N/A");
            topProductQties.Add(tp.TotalQty);
            topProductSales.Add(tp.TotalSales);
        }

        ViewBag.TopProductNames = topProductNames;
        ViewBag.TopProductQties = topProductQties;
        ViewBag.TopProductSales = topProductSales;

        // ---- Recent Orders ----
        var recentOrders = orders.OrderByDescending(o => o.OrderDate).Take(5).ToList();
        foreach (var order in recentOrders)
        {
            if (order.CustomerId.HasValue)
                order.Customer = await _unitOfWork.Customers.GetByIdAsync(order.CustomerId.Value);
        }
        ViewBag.RecentOrders = recentOrders;

        // ---- Low Stock Products ----
        var lowStock = products.Where(p => p.StockQuantity <= 10).OrderBy(p => p.StockQuantity).Take(5).ToList();
        ViewBag.LowStockProducts = lowStock;

        // ---- AI & Data Mining: Cross-selling + Revenue Forecast ----
        ViewBag.CrossSellPairs = await _analytics.GetCrossSellingPairsAsync(3);
        ViewBag.Forecast = await _analytics.GetRevenueForecastAsync(30, 7);

        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
