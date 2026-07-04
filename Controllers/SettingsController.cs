using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartPOS.Models;
using SmartPOS.Repositories;

namespace SmartPOS.Controllers;

[Authorize(Roles = "Admin")]
public class SettingsController : Controller
{
    private readonly IUnitOfWork _unitOfWork;

    public SettingsController(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IActionResult> Index()
    {
        var settingsList = await _unitOfWork.StoreSettings.GetAllAsync();
        var settings = settingsList.FirstOrDefault();

        if (settings == null)
        {
            // Create default settings if not exists
            settings = new StoreSettings
            {
                StoreName = "SmartPOS Store",
                Address = "TP. Hồ Chí Minh, Việt Nam",
                FooterNote = "Cảm ơn quý khách đã mua hàng!"
            };
            await _unitOfWork.StoreSettings.AddAsync(settings);
            await _unitOfWork.SaveAsync();
        }

        return View(settings);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(StoreSettings model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var settingsList = await _unitOfWork.StoreSettings.GetAllAsync();
        var existing = settingsList.FirstOrDefault();

        if (existing != null)
        {
            existing.StoreName = model.StoreName;
            existing.Address = model.Address;
            existing.Phone = model.Phone;
            existing.Email = model.Email;
            existing.TaxId = model.TaxId;
            existing.FooterNote = model.FooterNote;
            existing.BankId = model.BankId;
            existing.BankAccountNumber = model.BankAccountNumber;
            existing.BankAccountName = model.BankAccountName;
            _unitOfWork.StoreSettings.Update(existing);
        }
        else
        {
            await _unitOfWork.StoreSettings.AddAsync(model);
        }

        await _unitOfWork.SaveAsync();
        TempData["Success"] = "Đã lưu thông tin cửa hàng thành công!";
        return RedirectToAction(nameof(Index));
    }
}
