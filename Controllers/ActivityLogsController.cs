using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SmartPOS.Models;
using SmartPOS.Repositories;

namespace SmartPOS.Controllers;

[Authorize(Roles = "Admin")]
public class ActivityLogsController : Controller
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly UserManager<ApplicationUser> _userManager;

    public ActivityLogsController(IUnitOfWork unitOfWork, UserManager<ApplicationUser> userManager)
    {
        _unitOfWork = unitOfWork;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index(string? action, string? entityType, DateTime? startDate, DateTime? endDate, int page = 1)
    {
        const int pageSize = 20;

        var logs = await _unitOfWork.ActivityLogs.GetAllAsync();
        var filtered = logs.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(action))
            filtered = filtered.Where(l => l.Action == action);

        if (!string.IsNullOrWhiteSpace(entityType))
            filtered = filtered.Where(l => l.EntityType == entityType);

        if (startDate.HasValue)
            filtered = filtered.Where(l => l.Timestamp.Date >= startDate.Value.Date);

        if (endDate.HasValue)
            filtered = filtered.Where(l => l.Timestamp.Date <= endDate.Value.Date);

        var sorted = filtered.OrderByDescending(l => l.Timestamp).ToList();

        // Load user info
        foreach (var log in sorted)
        {
            log.User = await _userManager.FindByIdAsync(log.UserId);
        }

        // Pagination
        var totalItems = sorted.Count;
        var totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
        page = Math.Max(1, Math.Min(page, Math.Max(1, totalPages)));

        var pagedLogs = sorted.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        // Get distinct action types and entity types for dropdown filters
        ViewBag.ActionTypes = logs.Select(l => l.Action).Distinct().OrderBy(a => a).ToList();
        ViewBag.EntityTypes = logs.Where(l => l.EntityType != null).Select(l => l.EntityType!).Distinct().OrderBy(e => e).ToList();

        ViewBag.FilterAction = action;
        ViewBag.FilterEntityType = entityType;
        ViewBag.StartDate = startDate?.ToString("yyyy-MM-dd");
        ViewBag.EndDate = endDate?.ToString("yyyy-MM-dd");
        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalItems = totalItems;

        return View(pagedLogs);
    }
}
