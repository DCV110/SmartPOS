using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartPOS.Models;
using SmartPOS.Repositories;

namespace SmartPOS.Controllers;

[Authorize(Roles = "Admin")]
public class PromotionsController : Controller
{
    private readonly IUnitOfWork _unitOfWork;

    public PromotionsController(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IActionResult> Index()
    {
        var promotions = await _unitOfWork.Promotions.GetAllAsync();
        return View(promotions.OrderByDescending(p => p.IsActive).ThenByDescending(p => p.EndDate));
    }

    public IActionResult Create()
    {
        return View(new Promotion());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Id,Name,Description,DiscountType,DiscountValue,MinOrderAmount,MaxDiscountAmount,StartDate,EndDate,IsActive")] Promotion promotion)
    {
        if (ModelState.IsValid)
        {
            await _unitOfWork.Promotions.AddAsync(promotion);
            await _unitOfWork.SaveAsync();
            TempData["Success"] = $"Đã tạo khuyến mãi \"{promotion.Name}\" thành công!";
            return RedirectToAction(nameof(Index));
        }
        return View(promotion);
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var promotion = await _unitOfWork.Promotions.GetByIdAsync(id.Value);
        if (promotion == null) return NotFound();

        return View(promotion);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Description,DiscountType,DiscountValue,MinOrderAmount,MaxDiscountAmount,StartDate,EndDate,IsActive")] Promotion promotion)
    {
        if (id != promotion.Id) return NotFound();

        if (ModelState.IsValid)
        {
            _unitOfWork.Promotions.Update(promotion);
            await _unitOfWork.SaveAsync();
            TempData["Success"] = $"Đã cập nhật khuyến mãi \"{promotion.Name}\" thành công!";
            return RedirectToAction(nameof(Index));
        }
        return View(promotion);
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var promotion = await _unitOfWork.Promotions.GetByIdAsync(id.Value);
        if (promotion == null) return NotFound();

        return View(promotion);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var promotion = await _unitOfWork.Promotions.GetByIdAsync(id);
        if (promotion != null)
        {
            _unitOfWork.Promotions.Remove(promotion);
            await _unitOfWork.SaveAsync();
            TempData["Success"] = $"Đã xóa khuyến mãi \"{promotion.Name}\" thành công.";
        }
        return RedirectToAction(nameof(Index));
    }

    // ---- API: Get active promotions for POS ----
    [HttpGet]
    [Authorize(Roles = "Admin,Staff")]
    public async Task<IActionResult> GetActivePromotions()
    {
        var now = DateTime.Now;
        var promotions = await _unitOfWork.Promotions.FindAsync(p =>
            p.IsActive && p.StartDate <= now && p.EndDate >= now);

        var result = promotions.Select(p => new
        {
            p.Id,
            p.Name,
            p.Description,
            p.DiscountType,
            p.DiscountValue,
            p.MinOrderAmount,
            p.MaxDiscountAmount
        }).ToList();

        return Json(result);
    }

    // ---- Toggle Active Status ----
    [HttpPost]
    public async Task<IActionResult> ToggleActive(int id)
    {
        var promotion = await _unitOfWork.Promotions.GetByIdAsync(id);
        if (promotion == null) return NotFound();

        promotion.IsActive = !promotion.IsActive;
        _unitOfWork.Promotions.Update(promotion);
        await _unitOfWork.SaveAsync();

        TempData["Success"] = promotion.IsActive
            ? $"Đã kích hoạt khuyến mãi \"{promotion.Name}\"."
            : $"Đã tạm dừng khuyến mãi \"{promotion.Name}\".";

        return RedirectToAction(nameof(Index));
    }
}
