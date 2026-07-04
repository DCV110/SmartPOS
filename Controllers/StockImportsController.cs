using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SmartPOS.Models;
using SmartPOS.Repositories;
using SmartPOS.Services;

namespace SmartPOS.Controllers;

[Authorize(Roles = "Admin")]
public class StockImportsController : Controller
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IActivityLogService _activityLog;

    public StockImportsController(IUnitOfWork unitOfWork, UserManager<ApplicationUser> userManager, IActivityLogService activityLog)
    {
        _unitOfWork = unitOfWork;
        _userManager = userManager;
        _activityLog = activityLog;
    }

    // ---- List all stock imports ----
    public async Task<IActionResult> Index()
    {
        var imports = await _unitOfWork.StockImports.GetAllAsync();

        // Load product & user & supplier info
        foreach (var si in imports)
        {
            si.Product = await _unitOfWork.Products.GetByIdAsync(si.ProductId);
            si.User = await _userManager.FindByIdAsync(si.UserId);
            if (si.SupplierId.HasValue)
                si.SupplierEntity = await _unitOfWork.Suppliers.GetByIdAsync(si.SupplierId.Value);
        }

        return View(imports.OrderByDescending(s => s.ImportDate));
    }

    // ---- Create stock import (GET — render split-view page) ----
    public async Task<IActionResult> Create()
    {
        var suppliers = await _unitOfWork.Suppliers.FindAsync(s => s.IsActive);
        ViewData["SupplierId"] = new SelectList(suppliers, "Id", "Name");
        return View();
    }

    // ---- AJAX: Get all products with stock info ----
    [HttpGet]
    public async Task<IActionResult> GetProducts(string? query)
    {
        var products = await _unitOfWork.Products.GetAllAsync();

        var filtered = products
            .Where(p => string.IsNullOrEmpty(query) || p.Name.Contains(query, StringComparison.OrdinalIgnoreCase))
            .Select(p => new
            {
                p.Id,
                p.Name,
                p.Price,
                p.CostPrice,
                p.StockQuantity,
                p.ImageUrl,
                p.CategoryId
            })
            .OrderBy(p => p.Name)
            .ToList();

        return Json(filtered);
    }

    // ---- AJAX: Batch import (POST) ----
    [HttpPost]
    public async Task<IActionResult> BatchImport([FromBody] BatchImportRequest request)
    {
        if (request == null || request.Items == null || !request.Items.Any())
            return BadRequest("Danh sách nhập kho trống.");

        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId)) return Unauthorized();

        var importedItems = new List<string>();

        foreach (var item in request.Items)
        {
            if (item.Quantity <= 0) continue;

            var product = await _unitOfWork.Products.GetByIdAsync(item.ProductId);
            if (product == null) continue;

            // Create stock import record
            var stockImport = new StockImport
            {
                ProductId = item.ProductId,
                Quantity = item.Quantity,
                CostPrice = item.CostPrice,
                SupplierId = request.SupplierId > 0 ? request.SupplierId : null,
                Note = request.Note,
                ImportDate = DateTime.Now,
                UserId = userId
            };

            // Auto-fill supplier name if selected
            if (stockImport.SupplierId.HasValue)
            {
                var supplier = await _unitOfWork.Suppliers.GetByIdAsync(stockImport.SupplierId.Value);
                if (supplier != null)
                    stockImport.Supplier = supplier.Name;
            }

            // Increase stock
            product.StockQuantity += item.Quantity;

            // Update product's CostPrice to the latest import price
            if (item.CostPrice > 0)
            {
                product.CostPrice = item.CostPrice;
            }

            _unitOfWork.Products.Update(product);
            await _unitOfWork.StockImports.AddAsync(stockImport);

            importedItems.Add($"{item.Quantity} x {product.Name}");
        }

        await _unitOfWork.SaveAsync();

        // Audit log
        var summary = string.Join(", ", importedItems);
        await _activityLog.LogAsync(userId, "StockImport",
            $"Nhập kho: {summary}",
            "StockImport", 0);

        return Ok(new { message = $"Đã nhập kho thành công {importedItems.Count} sản phẩm.", items = importedItems });
    }
}

// ---- Request Models ----
public class BatchImportRequest
{
    public int? SupplierId { get; set; }
    public string? Note { get; set; }
    public List<BatchImportItem> Items { get; set; } = new();
}

public class BatchImportItem
{
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal CostPrice { get; set; }
}
