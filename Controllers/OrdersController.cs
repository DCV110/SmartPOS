using ClosedXML.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SmartPOS.Models;
using SmartPOS.Repositories;
using SmartPOS.Services;

namespace SmartPOS.Controllers;

[Authorize(Roles = "Admin,Staff")]
public class OrdersController : Controller
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IActivityLogService _activityLog;
    private const int PageSize = 15;

    public OrdersController(IUnitOfWork unitOfWork, UserManager<ApplicationUser> userManager, IActivityLogService activityLog)
    {
        _unitOfWork = unitOfWork;
        _userManager = userManager;
        _activityLog = activityLog;
    }

    public async Task<IActionResult> Index(string? search, string? status, DateTime? startDate, DateTime? endDate, int page = 1)
    {
        var orders = await _unitOfWork.Orders.GetAllAsync();

        // Load customer info for each order
        foreach (var order in orders)
        {
            if (order.CustomerId.HasValue)
            {
                order.Customer = await _unitOfWork.Customers.GetByIdAsync(order.CustomerId.Value);
            }
        }

        var filtered = orders.AsEnumerable();

        // Filter by search (customer name or phone, or order ID)
        if (!string.IsNullOrWhiteSpace(search))
        {
            var q = search.Trim().ToLower();
            filtered = filtered.Where(o =>
                o.Id.ToString().Contains(q) ||
                (o.Customer != null && o.Customer.Name.ToLower().Contains(q)) ||
                (o.Customer != null && !string.IsNullOrEmpty(o.Customer.Phone) && o.Customer.Phone.Contains(q))
            );
        }

        // Filter by status
        if (!string.IsNullOrWhiteSpace(status))
        {
            filtered = filtered.Where(o => o.Status == status);
        }

        // Filter by date range
        if (startDate.HasValue)
        {
            filtered = filtered.Where(o => o.OrderDate.Date >= startDate.Value.Date);
        }
        if (endDate.HasValue)
        {
            filtered = filtered.Where(o => o.OrderDate.Date <= endDate.Value.Date);
        }

        // Order by newest first
        var sortedList = filtered.OrderByDescending(o => o.OrderDate).ToList();

        // Pagination
        var totalItems = sortedList.Count;
        var totalPages = (int)Math.Ceiling(totalItems / (double)PageSize);
        page = Math.Max(1, Math.Min(page, Math.Max(1, totalPages)));

        var pagedOrders = sortedList.Skip((page - 1) * PageSize).Take(PageSize).ToList();

        // Pass filter values and pagination info to view
        ViewBag.Search = search;
        ViewBag.Status = status;
        ViewBag.StartDate = startDate?.ToString("yyyy-MM-dd");
        ViewBag.EndDate = endDate?.ToString("yyyy-MM-dd");
        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalItems = totalItems;

        return View(pagedOrders);
    }

    public async Task<IActionResult> Details(int id)
    {
        var order = await _unitOfWork.Orders.GetByIdAsync(id);
        if (order == null) return NotFound();

        // Load details manually because we didn't add Includes in generic repo
        var details = await _unitOfWork.OrderDetails.FindAsync(od => od.OrderId == id);
        
        foreach (var item in details)
        {
            item.Product = await _unitOfWork.Products.GetByIdAsync(item.ProductId);
        }

        order.OrderDetails = details.ToList();
        order.Customer = order.CustomerId.HasValue ? await _unitOfWork.Customers.GetByIdAsync(order.CustomerId.Value) : null;

        // Load store settings for invoice
        var settingsList = await _unitOfWork.StoreSettings.GetAllAsync();
        ViewBag.StoreSettings = settingsList.FirstOrDefault();

        return View(order);
    }

    // ---- Cancel Order ----
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var order = await _unitOfWork.Orders.GetByIdAsync(id);
        if (order == null) return NotFound();

        if (order.Status == "Cancelled")
        {
            TempData["Error"] = "Đơn hàng này đã bị hủy trước đó.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // 1. Restore stock for each product
        var details = await _unitOfWork.OrderDetails.FindAsync(od => od.OrderId == id);
        foreach (var item in details)
        {
            var product = await _unitOfWork.Products.GetByIdAsync(item.ProductId);
            if (product != null)
            {
                product.StockQuantity += item.Quantity;
                _unitOfWork.Products.Update(product);
            }
        }

        // 2. Restore loyalty points (if any were used or earned)
        if (order.CustomerId.HasValue)
        {
            var customer = await _unitOfWork.Customers.GetByIdAsync(order.CustomerId.Value);
            if (customer != null)
            {
                // Restore points that were used
                customer.LoyaltyPoints += order.PointsUsed;
                // Remove points that were earned
                customer.LoyaltyPoints -= order.PointsEarned;
                // Ensure points don't go negative
                if (customer.LoyaltyPoints < 0) customer.LoyaltyPoints = 0;

                _unitOfWork.Customers.Update(customer);
            }
        }

        // 3. Update order status
        order.Status = "Cancelled";
        _unitOfWork.Orders.Update(order);

        await _unitOfWork.SaveAsync();

        // Audit log
        var userId = _userManager.GetUserId(User) ?? "";
        await _activityLog.LogAsync(userId, "CancelOrder",
            $"Hủy đơn hàng #{id} — {order.TotalAmount:N0}₫",
            "Order", id);

        TempData["Success"] = $"Đã hủy đơn hàng #{id} thành công. Tồn kho và điểm thưởng đã được hoàn lại.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // ---- Export Orders to Excel ----
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ExportExcel(string? search, string? status, DateTime? startDate, DateTime? endDate)
    {
        var orders = await _unitOfWork.Orders.GetAllAsync();

        foreach (var order in orders)
        {
            if (order.CustomerId.HasValue)
                order.Customer = await _unitOfWork.Customers.GetByIdAsync(order.CustomerId.Value);
        }

        var filtered = orders.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var q = search.Trim().ToLower();
            filtered = filtered.Where(o =>
                o.Id.ToString().Contains(q) ||
                (o.Customer != null && o.Customer.Name.ToLower().Contains(q)) ||
                (o.Customer != null && !string.IsNullOrEmpty(o.Customer.Phone) && o.Customer.Phone.Contains(q))
            );
        }
        if (!string.IsNullOrWhiteSpace(status))
            filtered = filtered.Where(o => o.Status == status);
        if (startDate.HasValue)
            filtered = filtered.Where(o => o.OrderDate.Date >= startDate.Value.Date);
        if (endDate.HasValue)
            filtered = filtered.Where(o => o.OrderDate.Date <= endDate.Value.Date);

        var sortedList = filtered.OrderByDescending(o => o.OrderDate).ToList();

        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Đơn Hàng");

        // Header
        ws.Cell(1, 1).Value = "Mã ĐH";
        ws.Cell(1, 2).Value = "Khách Hàng";
        ws.Cell(1, 3).Value = "SĐT";
        ws.Cell(1, 4).Value = "Ngày Đặt";
        ws.Cell(1, 5).Value = "Thanh Toán";
        ws.Cell(1, 6).Value = "Tổng Tiền";
        ws.Cell(1, 7).Value = "Giảm Giá";
        ws.Cell(1, 8).Value = "Trạng Thái";

        var headerRange = ws.Range(1, 1, 1, 8);
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#6366f1");
        headerRange.Style.Font.FontColor = XLColor.White;
        headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

        int row = 2;
        foreach (var o in sortedList)
        {
            ws.Cell(row, 1).Value = o.Id;
            ws.Cell(row, 2).Value = o.Customer?.Name ?? "Khách Vãng Lai";
            ws.Cell(row, 3).Value = o.Customer?.Phone ?? "";
            ws.Cell(row, 4).Value = o.OrderDate.ToString("dd/MM/yyyy HH:mm");
            ws.Cell(row, 5).Value = o.PaymentMethod switch
            {
                "BankTransfer" => "Chuyển khoản",
                "Card" => "Thẻ",
                _ => "Tiền mặt"
            };
            ws.Cell(row, 6).Value = o.TotalAmount;
            ws.Cell(row, 6).Style.NumberFormat.Format = "#,##0";
            ws.Cell(row, 7).Value = o.DiscountAmount;
            ws.Cell(row, 7).Style.NumberFormat.Format = "#,##0";
            ws.Cell(row, 8).Value = o.Status == "Completed" ? "Hoàn thành" : o.Status == "Cancelled" ? "Đã hủy" : o.Status;
            row++;
        }

        ws.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;

        var fileName = $"DonHang_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
        return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
    }
}
