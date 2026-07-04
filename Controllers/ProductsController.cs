using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using SmartPOS.Data;
using SmartPOS.Models;
using SmartPOS.Repositories;

namespace SmartPOS.Controllers;

[Authorize(Roles = "Admin")]
public class ProductsController : Controller
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IWebHostEnvironment _env;
    private readonly ApplicationDbContext _context;

    public ProductsController(IUnitOfWork unitOfWork, IWebHostEnvironment env, ApplicationDbContext context)
    {
        _unitOfWork = unitOfWork;
        _env = env;
        _context = context;
    }

    public async Task<IActionResult> Index(string? search, int? categoryId)
    {
        var query = _context.Products.Include(p => p.Category).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var keyword = search.Trim().ToLower();
            query = query.Where(p => p.Name.ToLower().Contains(keyword)
                                  || (p.Barcode != null && p.Barcode.Contains(keyword)));
        }

        if (categoryId.HasValue && categoryId.Value > 0)
        {
            query = query.Where(p => p.CategoryId == categoryId.Value);
        }

        var products = await query.OrderBy(p => p.Name).ToListAsync();

        // Pass filter values and categories to View
        ViewBag.Search = search;
        ViewBag.CategoryId = categoryId;
        ViewBag.Categories = await _unitOfWork.Categories.GetAllAsync();

        return View(products);
    }

    public async Task<IActionResult> Create()
    {
        ViewData["CategoryId"] = new SelectList(await _unitOfWork.Categories.GetAllAsync(), "Id", "Name");
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Id,Name,Barcode,Price,CostPrice,ImageUrl,StockQuantity,CategoryId")] Product product, IFormFile? ImageFile)
    {
        if (ImageFile != null && ImageFile.Length > 0)
        {
            product.ImageUrl = await SaveImageAsync(ImageFile);
            ModelState.Remove("ImageUrl");
        }

        if (ModelState.IsValid)
        {
            await _unitOfWork.Products.AddAsync(product);
            await _unitOfWork.SaveAsync();
            return RedirectToAction(nameof(Index));
        }
        ViewData["CategoryId"] = new SelectList(await _unitOfWork.Categories.GetAllAsync(), "Id", "Name", product.CategoryId);
        return View(product);
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var product = await _unitOfWork.Products.GetByIdAsync(id.Value);
        if (product == null) return NotFound();

        ViewData["CategoryId"] = new SelectList(await _unitOfWork.Categories.GetAllAsync(), "Id", "Name", product.CategoryId);
        return View(product);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Barcode,Price,CostPrice,ImageUrl,StockQuantity,CategoryId")] Product product, IFormFile? ImageFile)
    {
        if (id != product.Id) return NotFound();

        if (ImageFile != null && ImageFile.Length > 0)
        {
            product.ImageUrl = await SaveImageAsync(ImageFile);
            ModelState.Remove("ImageUrl");
        }

        if (ModelState.IsValid)
        {
            _unitOfWork.Products.Update(product);
            await _unitOfWork.SaveAsync();
            return RedirectToAction(nameof(Index));
        }
        ViewData["CategoryId"] = new SelectList(await _unitOfWork.Categories.GetAllAsync(), "Id", "Name", product.CategoryId);
        return View(product);
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var product = await _unitOfWork.Products.GetByIdAsync(id.Value);
        if (product == null) return NotFound();

        // Check FK references
        var orderDetails = await _unitOfWork.OrderDetails.FindAsync(od => od.ProductId == id.Value);
        var stockImports = await _unitOfWork.StockImports.FindAsync(si => si.ProductId == id.Value);
        ViewBag.OrderDetailCount = orderDetails.Count();
        ViewBag.StockImportCount = stockImports.Count();

        return View(product);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var product = await _unitOfWork.Products.GetByIdAsync(id);
        if (product != null)
        {
            // Check if product is referenced by orders or stock imports
            var orderDetails = await _unitOfWork.OrderDetails.FindAsync(od => od.ProductId == id);
            if (orderDetails.Any())
            {
                TempData["Error"] = $"Không thể xóa sản phẩm \"{product.Name}\" vì đã tồn tại trong {orderDetails.Count()} đơn hàng!";
                return RedirectToAction(nameof(Index));
            }

            var stockImports = await _unitOfWork.StockImports.FindAsync(si => si.ProductId == id);
            if (stockImports.Any())
            {
                TempData["Error"] = $"Không thể xóa sản phẩm \"{product.Name}\" vì đã có {stockImports.Count()} phiếu nhập kho liên quan!";
                return RedirectToAction(nameof(Index));
            }

            _unitOfWork.Products.Remove(product);
            await _unitOfWork.SaveAsync();
            TempData["Success"] = $"Đã xóa sản phẩm \"{product.Name}\" thành công.";
        }
        return RedirectToAction(nameof(Index));
    }

    // ---- Image Upload Helper ----
    private async Task<string> SaveImageAsync(IFormFile file)
    {
        var uploadsDir = Path.Combine(_env.WebRootPath, "uploads", "products");
        Directory.CreateDirectory(uploadsDir);

        var fileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
        var filePath = Path.Combine(uploadsDir, fileName);

        using (var stream = new FileStream(filePath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        return "/uploads/products/" + fileName;
    }
}
