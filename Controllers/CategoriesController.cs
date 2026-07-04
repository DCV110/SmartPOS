using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartPOS.Models;
using SmartPOS.Repositories;

namespace SmartPOS.Controllers;

[Authorize(Roles = "Admin")]
public class CategoriesController : Controller
{
    private readonly IUnitOfWork _unitOfWork;

    public CategoriesController(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IActionResult> Index()
    {
        var categories = await _unitOfWork.Categories.GetAllAsync();
        return View(categories);
    }

    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Id,Name,Description")] Category category)
    {
        if (ModelState.IsValid)
        {
            await _unitOfWork.Categories.AddAsync(category);
            await _unitOfWork.SaveAsync();
            return RedirectToAction(nameof(Index));
        }
        return View(category);
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var category = await _unitOfWork.Categories.GetByIdAsync(id.Value);
        if (category == null) return NotFound();

        return View(category);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Description")] Category category)
    {
        if (id != category.Id) return NotFound();

        if (ModelState.IsValid)
        {
            _unitOfWork.Categories.Update(category);
            await _unitOfWork.SaveAsync();
            return RedirectToAction(nameof(Index));
        }
        return View(category);
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var category = await _unitOfWork.Categories.GetByIdAsync(id.Value);
        if (category == null) return NotFound();

        // Check FK references
        var products = await _unitOfWork.Products.FindAsync(p => p.CategoryId == id.Value);
        ViewBag.ProductCount = products.Count();

        return View(category);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var category = await _unitOfWork.Categories.GetByIdAsync(id);
        if (category != null)
        {
            // Check if category has products
            var products = await _unitOfWork.Products.FindAsync(p => p.CategoryId == id);
            if (products.Any())
            {
                TempData["Error"] = $"Không thể xóa danh mục \"{category.Name}\" vì đang chứa {products.Count()} sản phẩm!";
                return RedirectToAction(nameof(Index));
            }

            _unitOfWork.Categories.Remove(category);
            await _unitOfWork.SaveAsync();
            TempData["Success"] = $"Đã xóa danh mục \"{category.Name}\" thành công.";
        }
        return RedirectToAction(nameof(Index));
    }
}
