using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartPOS.Models;
using SmartPOS.Repositories;

namespace SmartPOS.Controllers;

[Authorize(Roles = "Admin")]
public class SuppliersController : Controller
{
    private readonly IUnitOfWork _unitOfWork;

    public SuppliersController(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IActionResult> Index()
    {
        var suppliers = await _unitOfWork.Suppliers.GetAllAsync();

        // Load import count for each supplier
        var allImports = await _unitOfWork.StockImports.GetAllAsync();
        var supplierStats = new Dictionary<int, (int ImportCount, decimal TotalCost)>();

        foreach (var s in suppliers)
        {
            var imports = allImports.Where(i => i.SupplierId == s.Id);
            supplierStats[s.Id] = (imports.Count(), imports.Sum(i => i.CostPrice * i.Quantity));
        }

        ViewBag.SupplierStats = supplierStats;
        return View(suppliers.OrderByDescending(s => s.CreatedAt));
    }

    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Phone,Email,Address,Note")] Supplier supplier)
    {
        ModelState.Remove("StockImports");
        if (ModelState.IsValid)
        {
            supplier.CreatedAt = DateTime.Now;
            await _unitOfWork.Suppliers.AddAsync(supplier);
            await _unitOfWork.SaveAsync();
            TempData["Success"] = $"Đã thêm nhà cung cấp \"{supplier.Name}\" thành công.";
            return RedirectToAction(nameof(Index));
        }
        return View(supplier);
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var supplier = await _unitOfWork.Suppliers.GetByIdAsync(id.Value);
        if (supplier == null) return NotFound();
        return View(supplier);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Phone,Email,Address,Note,IsActive")] Supplier supplier)
    {
        if (id != supplier.Id) return NotFound();

        ModelState.Remove("StockImports");
        if (ModelState.IsValid)
        {
            var existing = await _unitOfWork.Suppliers.GetByIdAsync(id);
            if (existing == null) return NotFound();

            existing.Name = supplier.Name;
            existing.Phone = supplier.Phone;
            existing.Email = supplier.Email;
            existing.Address = supplier.Address;
            existing.Note = supplier.Note;
            existing.IsActive = supplier.IsActive;

            _unitOfWork.Suppliers.Update(existing);
            await _unitOfWork.SaveAsync();
            TempData["Success"] = $"Đã cập nhật nhà cung cấp \"{supplier.Name}\".";
            return RedirectToAction(nameof(Index));
        }
        return View(supplier);
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var supplier = await _unitOfWork.Suppliers.GetByIdAsync(id.Value);
        if (supplier == null) return NotFound();

        // Check if supplier has stock imports
        var imports = await _unitOfWork.StockImports.FindAsync(si => si.SupplierId == id);
        ViewBag.ImportCount = imports.Count();
        return View(supplier);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var supplier = await _unitOfWork.Suppliers.GetByIdAsync(id);
        if (supplier != null)
        {
            // Check if supplier has stock imports
            var imports = await _unitOfWork.StockImports.FindAsync(si => si.SupplierId == id);
            if (imports.Any())
            {
                TempData["Error"] = $"Không thể xóa nhà cung cấp \"{supplier.Name}\" vì đã có {imports.Count()} phiếu nhập kho liên quan!";
                return RedirectToAction(nameof(Index));
            }

            _unitOfWork.Suppliers.Remove(supplier);
            await _unitOfWork.SaveAsync();
            TempData["Success"] = $"Đã xóa nhà cung cấp \"{supplier.Name}\" thành công.";
        }
        return RedirectToAction(nameof(Index));
    }
}
