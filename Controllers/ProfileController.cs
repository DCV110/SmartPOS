using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SmartPOS.Models;
using System.ComponentModel.DataAnnotations;

namespace SmartPOS.Controllers;

[Authorize]
public class ProfileController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;

    public ProfileController(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    // ---- View / Edit Profile ----
    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return RedirectToAction("Login", "Account", new { area = "Identity" });

        var model = new ProfileViewModel
        {
            FullName = user.FullName ?? "",
            Email = user.Email ?? "",
            PhoneNumber = user.PhoneNumber ?? ""
        };

        var roles = await _userManager.GetRolesAsync(user);
        ViewBag.Role = roles.FirstOrDefault() ?? "User";
        ViewBag.UserName = user.UserName;

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(ProfileViewModel model)
    {
        if (!ModelState.IsValid)
        {
            var roles2 = await _userManager.GetRolesAsync((await _userManager.GetUserAsync(User))!);
            ViewBag.Role = roles2.FirstOrDefault() ?? "User";
            ViewBag.UserName = (await _userManager.GetUserAsync(User))?.UserName;
            return View(model);
        }

        var user = await _userManager.GetUserAsync(User);
        if (user == null) return NotFound();

        user.FullName = model.FullName;
        user.PhoneNumber = model.PhoneNumber;

        var result = await _userManager.UpdateAsync(user);
        if (result.Succeeded)
        {
            TempData["Success"] = "Đã cập nhật hồ sơ thành công!";
        }
        else
        {
            foreach (var err in result.Errors)
                ModelState.AddModelError("", err.Description);
        }

        var roles = await _userManager.GetRolesAsync(user);
        ViewBag.Role = roles.FirstOrDefault() ?? "User";
        ViewBag.UserName = user.UserName;
        return View(model);
    }

    // ---- Change Password ----
    public IActionResult ChangePassword()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = await _userManager.GetUserAsync(User);
        if (user == null) return NotFound();

        var result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
        if (result.Succeeded)
        {
            await _signInManager.RefreshSignInAsync(user);
            TempData["Success"] = "Đã đổi mật khẩu thành công!";
            return RedirectToAction(nameof(Index));
        }

        foreach (var err in result.Errors)
        {
            if (err.Code == "PasswordMismatch")
                ModelState.AddModelError("CurrentPassword", "Mật khẩu hiện tại không đúng.");
            else
                ModelState.AddModelError("", err.Description);
        }

        return View(model);
    }
}

public class ProfileViewModel
{
    [Display(Name = "Họ Tên")]
    [StringLength(100)]
    public string? FullName { get; set; }

    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Số Điện Thoại")]
    [StringLength(20)]
    public string? PhoneNumber { get; set; }
}

public class ChangePasswordViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập mật khẩu hiện tại")]
    [DataType(DataType.Password)]
    [Display(Name = "Mật Khẩu Hiện Tại")]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới")]
    [StringLength(100, ErrorMessage = "Mật khẩu phải có ít nhất {2} ký tự.", MinimumLength = 6)]
    [DataType(DataType.Password)]
    [Display(Name = "Mật Khẩu Mới")]
    public string NewPassword { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Display(Name = "Xác Nhận Mật Khẩu Mới")]
    [Compare("NewPassword", ErrorMessage = "Mật khẩu xác nhận không khớp.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
