using ClosedXML.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartPOS.Repositories;
using SmartPOS.Services;

namespace SmartPOS.Controllers;

[Authorize(Roles = "Admin")]
public class ReportsController : Controller
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAnalyticsService _analytics;

    public ReportsController(IUnitOfWork unitOfWork, IAnalyticsService analytics)
    {
        _unitOfWork = unitOfWork;
        _analytics = analytics;
    }

    public async Task<IActionResult> Index(DateTime? startDate, DateTime? endDate)
    {
        var start = startDate ?? DateTime.Today.AddDays(-30);
        var end = endDate ?? DateTime.Today;
        end = end.Date.AddDays(1).AddSeconds(-1); // End of day

        ViewBag.StartDate = start.ToString("yyyy-MM-dd");
        ViewBag.EndDate = end.Date.ToString("yyyy-MM-dd");

        var allOrders = await _unitOfWork.Orders.GetAllAsync();
        var filteredOrders = allOrders
            .Where(o => o.OrderDate >= start && o.OrderDate <= end)
            .ToList();

        var completedOrders = filteredOrders.Where(o => o.Status == "Completed").ToList();

        // Load order details for profit calculation
        var allOrderDetails = await _unitOfWork.OrderDetails.GetAllAsync();
        var orderIds = completedOrders.Select(o => o.Id).ToHashSet();
        var filteredDetails = allOrderDetails.Where(od => orderIds.Contains(od.OrderId)).ToList();

        // Summary stats
        var totalRevenue = completedOrders.Sum(o => o.TotalAmount);
        var totalCost = filteredDetails.Sum(od => od.CostPrice * od.Quantity);
        var totalProfit = totalRevenue - totalCost;

        ViewBag.TotalRevenue = totalRevenue;
        ViewBag.TotalCost = totalCost;
        ViewBag.TotalProfit = totalProfit;
        ViewBag.TotalOrders = filteredOrders.Count;
        ViewBag.CompletedOrders = completedOrders.Count;
        ViewBag.AvgOrderValue = completedOrders.Any() ? completedOrders.Average(o => o.TotalAmount) : 0;

        // ---- Profit/Loss by Period: Today, This Week, This Month, This Year ----
        var today = DateTime.Today;
        var weekStart = today.AddDays(-(int)today.DayOfWeek + (int)DayOfWeek.Monday);
        if (today.DayOfWeek == DayOfWeek.Sunday) weekStart = weekStart.AddDays(-7);
        var monthStart = new DateTime(today.Year, today.Month, 1);
        var yearStart = new DateTime(today.Year, 1, 1);

        // All completed orders (unfiltered by date range)
        var allCompletedOrders = allOrders.Where(o => o.Status == "Completed").ToList();
        var allCompletedIds = allCompletedOrders.Select(o => o.Id).ToHashSet();
        var allDetails = allOrderDetails.Where(od => allCompletedIds.Contains(od.OrderId)).ToList();

        // Today
        var todayOrders = allCompletedOrders.Where(o => o.OrderDate.Date == today).ToList();
        var todayOrderIds = todayOrders.Select(o => o.Id).ToHashSet();
        var todayDetails = allDetails.Where(od => todayOrderIds.Contains(od.OrderId)).ToList();
        ViewBag.TodayRevenue = todayOrders.Sum(o => o.TotalAmount);
        ViewBag.TodayCost = todayDetails.Sum(od => od.CostPrice * od.Quantity);
        ViewBag.TodayProfit = (decimal)ViewBag.TodayRevenue - (decimal)ViewBag.TodayCost;
        ViewBag.TodayOrders = todayOrders.Count;

        // This Week
        var weekOrders = allCompletedOrders.Where(o => o.OrderDate.Date >= weekStart && o.OrderDate.Date <= today).ToList();
        var weekOrderIds = weekOrders.Select(o => o.Id).ToHashSet();
        var weekDetails = allDetails.Where(od => weekOrderIds.Contains(od.OrderId)).ToList();
        ViewBag.WeekRevenue = weekOrders.Sum(o => o.TotalAmount);
        ViewBag.WeekCost = weekDetails.Sum(od => od.CostPrice * od.Quantity);
        ViewBag.WeekProfit = (decimal)ViewBag.WeekRevenue - (decimal)ViewBag.WeekCost;
        ViewBag.WeekOrders = weekOrders.Count;

        // This Month
        var monthOrders = allCompletedOrders.Where(o => o.OrderDate.Date >= monthStart && o.OrderDate.Date <= today).ToList();
        var monthOrderIds = monthOrders.Select(o => o.Id).ToHashSet();
        var monthDetails = allDetails.Where(od => monthOrderIds.Contains(od.OrderId)).ToList();
        ViewBag.MonthRevenue = monthOrders.Sum(o => o.TotalAmount);
        ViewBag.MonthCost = monthDetails.Sum(od => od.CostPrice * od.Quantity);
        ViewBag.MonthProfit = (decimal)ViewBag.MonthRevenue - (decimal)ViewBag.MonthCost;
        ViewBag.MonthOrders = monthOrders.Count;

        // This Year
        var yearOrders = allCompletedOrders.Where(o => o.OrderDate.Date >= yearStart && o.OrderDate.Date <= today).ToList();
        var yearOrderIds = yearOrders.Select(o => o.Id).ToHashSet();
        var yearDetails = allDetails.Where(od => yearOrderIds.Contains(od.OrderId)).ToList();
        ViewBag.YearRevenue = yearOrders.Sum(o => o.TotalAmount);
        ViewBag.YearCost = yearDetails.Sum(od => od.CostPrice * od.Quantity);
        ViewBag.YearProfit = (decimal)ViewBag.YearRevenue - (decimal)ViewBag.YearCost;
        ViewBag.YearOrders = yearOrders.Count;

        // Revenue by day for chart
        var days = Enumerable.Range(0, (end.Date - start.Date).Days + 1)
            .Select(i => start.Date.AddDays(i))
            .ToList();

        var revenueByDay = days.Select(day =>
            completedOrders
                .Where(o => o.OrderDate.Date == day)
                .Sum(o => o.TotalAmount)
        ).ToList();

        // Profit by day for chart
        var profitByDay = days.Select(day =>
        {
            var dayOrders2 = completedOrders.Where(o => o.OrderDate.Date == day).ToList();
            var dayOrderIds2 = dayOrders2.Select(o => o.Id).ToHashSet();
            var dayDetails2 = filteredDetails.Where(od => dayOrderIds2.Contains(od.OrderId)).ToList();
            var dayRevenue = dayOrders2.Sum(o => o.TotalAmount);
            var dayCost = dayDetails2.Sum(od => od.CostPrice * od.Quantity);
            return dayRevenue - dayCost;
        }).ToList();

        ViewBag.ChartLabels = days.Select(d => d.ToString("dd/MM")).ToList();
        ViewBag.ChartData = revenueByDay;
        ViewBag.ProfitByDay = profitByDay;

        // Orders by day for bar chart
        var ordersByDay = days.Select(day =>
            filteredOrders.Count(o => o.OrderDate.Date == day)
        ).ToList();
        ViewBag.OrdersByDay = ordersByDay;

        // Top products
        var topProducts = filteredDetails
            .GroupBy(od => od.ProductId)
            .Select(g => new { ProductId = g.Key, TotalQty = g.Sum(x => x.Quantity), TotalSales = g.Sum(x => x.Quantity * x.UnitPrice), TotalCost = g.Sum(x => x.Quantity * x.CostPrice) })
            .OrderByDescending(x => x.TotalSales)
            .Take(10)
            .ToList();

        var topProductData = new List<dynamic>();
        foreach (var tp in topProducts)
        {
            var prod = await _unitOfWork.Products.GetByIdAsync(tp.ProductId);
            topProductData.Add(new { Name = prod?.Name ?? "N/A", Qty = tp.TotalQty, Sales = tp.TotalSales, Cost = tp.TotalCost, Profit = tp.TotalSales - tp.TotalCost });
        }
        ViewBag.TopProducts = topProductData;

        // Revenue by category
        var catRevenue = new Dictionary<string, decimal>();
        foreach (var detail in filteredDetails)
        {
            var product = await _unitOfWork.Products.GetByIdAsync(detail.ProductId);
            if (product != null)
            {
                var category = await _unitOfWork.Categories.GetByIdAsync(product.CategoryId);
                var catName = category?.Name ?? "Other";
                if (!catRevenue.ContainsKey(catName)) catRevenue[catName] = 0;
                catRevenue[catName] += detail.Quantity * detail.UnitPrice;
            }
        }
        ViewBag.CatNames = catRevenue.Keys.ToList();
        ViewBag.CatRevenues = catRevenue.Values.ToList();

        // ═══════════════════════════════════════════════════════════
        // AI & DATA MINING: Cross-selling + Revenue Forecast
        // ═══════════════════════════════════════════════════════════
        ViewBag.CrossSellPairs = await _analytics.GetCrossSellingPairsAsync(5);
        ViewBag.Forecast = await _analytics.GetRevenueForecastAsync(30, 7);

        return View();
    }

    // ---- Export Report to Excel ----
    public async Task<IActionResult> ExportExcel(DateTime? startDate, DateTime? endDate)
    {
        var start = startDate ?? DateTime.Today.AddDays(-30);
        var end = endDate ?? DateTime.Today;
        end = end.Date.AddDays(1).AddSeconds(-1);

        var allOrders = await _unitOfWork.Orders.GetAllAsync();
        var filteredOrders = allOrders
            .Where(o => o.OrderDate >= start && o.OrderDate <= end)
            .ToList();
        var completedOrders = filteredOrders.Where(o => o.Status == "Completed").ToList();

        // Load customer info
        foreach (var order in filteredOrders)
        {
            if (order.CustomerId.HasValue)
                order.Customer = await _unitOfWork.Customers.GetByIdAsync(order.CustomerId.Value);
        }

        // Load order details and products
        var allOrderDetails = await _unitOfWork.OrderDetails.GetAllAsync();
        var orderIds = completedOrders.Select(o => o.Id).ToHashSet();
        var filteredDetails = allOrderDetails.Where(od => orderIds.Contains(od.OrderId)).ToList();

        using var workbook = new XLWorkbook();

        // ===== Sheet 1: Tổng Quan =====
        var ws1 = workbook.Worksheets.Add("Tổng Quan");
        ws1.Cell(1, 1).Value = "BÁO CÁO DOANH THU & LỢI NHUẬN";
        ws1.Cell(1, 1).Style.Font.Bold = true;
        ws1.Cell(1, 1).Style.Font.FontSize = 16;
        ws1.Range(1, 1, 1, 4).Merge();

        ws1.Cell(2, 1).Value = $"Từ {start:dd/MM/yyyy} đến {end:dd/MM/yyyy}";
        ws1.Cell(2, 1).Style.Font.Italic = true;
        ws1.Cell(2, 1).Style.Font.FontColor = XLColor.Gray;
        ws1.Range(2, 1, 2, 4).Merge();

        ws1.Cell(4, 1).Value = "Chỉ Số";
        ws1.Cell(4, 2).Value = "Giá Trị";
        ws1.Range(4, 1, 4, 2).Style.Font.Bold = true;
        ws1.Range(4, 1, 4, 2).Style.Fill.BackgroundColor = XLColor.FromHtml("#6366f1");
        ws1.Range(4, 1, 4, 2).Style.Font.FontColor = XLColor.White;

        var totalRevenue = completedOrders.Sum(o => o.TotalAmount);
        var totalCost = filteredDetails.Sum(od => od.CostPrice * od.Quantity);
        var totalProfit = totalRevenue - totalCost;

        ws1.Cell(5, 1).Value = "Tổng Doanh Thu";
        ws1.Cell(5, 2).Value = totalRevenue;
        ws1.Cell(5, 2).Style.NumberFormat.Format = "#,##0 ₫";
        ws1.Cell(6, 1).Value = "Tổng Giá Vốn";
        ws1.Cell(6, 2).Value = totalCost;
        ws1.Cell(6, 2).Style.NumberFormat.Format = "#,##0 ₫";
        ws1.Cell(7, 1).Value = "Lợi Nhuận";
        ws1.Cell(7, 2).Value = totalProfit;
        ws1.Cell(7, 2).Style.NumberFormat.Format = "#,##0 ₫";
        ws1.Cell(7, 2).Style.Font.FontColor = totalProfit >= 0 ? XLColor.FromHtml("#10b981") : XLColor.FromHtml("#ef4444");
        ws1.Cell(7, 2).Style.Font.Bold = true;
        ws1.Cell(8, 1).Value = "Tổng Đơn Hàng";
        ws1.Cell(8, 2).Value = filteredOrders.Count;
        ws1.Cell(9, 1).Value = "Đơn Hoàn Thành";
        ws1.Cell(9, 2).Value = completedOrders.Count;
        ws1.Cell(10, 1).Value = "Đơn Hủy";
        ws1.Cell(10, 2).Value = filteredOrders.Count(o => o.Status == "Cancelled");
        ws1.Cell(11, 1).Value = "Giá Trị Trung Bình / Đơn";
        ws1.Cell(11, 2).Value = completedOrders.Any() ? completedOrders.Average(o => o.TotalAmount) : 0;
        ws1.Cell(11, 2).Style.NumberFormat.Format = "#,##0 ₫";

        ws1.Columns().AdjustToContents();

        // ===== Sheet 2: Danh Sách Đơn Hàng =====
        var ws2 = workbook.Worksheets.Add("Đơn Hàng");
        string[] headers = { "Mã ĐH", "Khách Hàng", "SĐT", "Ngày Đặt", "Thanh Toán", "Tổng Tiền", "Giảm Giá", "Trạng Thái" };
        for (int i = 0; i < headers.Length; i++)
        {
            ws2.Cell(1, i + 1).Value = headers[i];
        }
        var hdrRange = ws2.Range(1, 1, 1, headers.Length);
        hdrRange.Style.Font.Bold = true;
        hdrRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#6366f1");
        hdrRange.Style.Font.FontColor = XLColor.White;
        hdrRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

        int row = 2;
        foreach (var o in filteredOrders.OrderByDescending(o => o.OrderDate))
        {
            ws2.Cell(row, 1).Value = o.Id;
            ws2.Cell(row, 2).Value = o.Customer?.Name ?? "Khách Vãng Lai";
            ws2.Cell(row, 3).Value = o.Customer?.Phone ?? "";
            ws2.Cell(row, 4).Value = o.OrderDate.ToString("dd/MM/yyyy HH:mm");
            ws2.Cell(row, 5).Value = o.PaymentMethod switch
            {
                "BankTransfer" => "Chuyển khoản",
                "Card" => "Thẻ",
                _ => "Tiền mặt"
            };
            ws2.Cell(row, 6).Value = o.TotalAmount;
            ws2.Cell(row, 6).Style.NumberFormat.Format = "#,##0";
            ws2.Cell(row, 7).Value = o.DiscountAmount;
            ws2.Cell(row, 7).Style.NumberFormat.Format = "#,##0";
            ws2.Cell(row, 8).Value = o.Status == "Completed" ? "Hoàn thành" : o.Status == "Cancelled" ? "Đã hủy" : o.Status;

            if (o.Status == "Cancelled")
            {
                ws2.Range(row, 1, row, headers.Length).Style.Font.FontColor = XLColor.FromHtml("#ef4444");
            }
            row++;
        }
        ws2.Columns().AdjustToContents();

        // ===== Sheet 3: Top Sản Phẩm (with Profit) =====
        var ws3 = workbook.Worksheets.Add("Top Sản Phẩm");
        ws3.Cell(1, 1).Value = "#";
        ws3.Cell(1, 2).Value = "Sản Phẩm";
        ws3.Cell(1, 3).Value = "Số Lượng Bán";
        ws3.Cell(1, 4).Value = "Doanh Thu";
        ws3.Cell(1, 5).Value = "Giá Vốn";
        ws3.Cell(1, 6).Value = "Lợi Nhuận";
        var hdr3 = ws3.Range(1, 1, 1, 6);
        hdr3.Style.Font.Bold = true;
        hdr3.Style.Fill.BackgroundColor = XLColor.FromHtml("#6366f1");
        hdr3.Style.Font.FontColor = XLColor.White;

        var topProducts = filteredDetails
            .GroupBy(od => od.ProductId)
            .Select(g => new { ProductId = g.Key, TotalQty = g.Sum(x => x.Quantity), TotalSales = g.Sum(x => x.Quantity * x.UnitPrice), TotalCost = g.Sum(x => x.Quantity * x.CostPrice) })
            .OrderByDescending(x => x.TotalSales)
            .Take(10)
            .ToList();

        row = 2;
        int rank = 1;
        foreach (var tp in topProducts)
        {
            var prod = await _unitOfWork.Products.GetByIdAsync(tp.ProductId);
            ws3.Cell(row, 1).Value = rank;
            ws3.Cell(row, 2).Value = prod?.Name ?? "N/A";
            ws3.Cell(row, 3).Value = tp.TotalQty;
            ws3.Cell(row, 4).Value = tp.TotalSales;
            ws3.Cell(row, 4).Style.NumberFormat.Format = "#,##0";
            ws3.Cell(row, 5).Value = tp.TotalCost;
            ws3.Cell(row, 5).Style.NumberFormat.Format = "#,##0";
            ws3.Cell(row, 6).Value = tp.TotalSales - tp.TotalCost;
            ws3.Cell(row, 6).Style.NumberFormat.Format = "#,##0";
            ws3.Cell(row, 6).Style.Font.FontColor = (tp.TotalSales - tp.TotalCost) >= 0 ? XLColor.FromHtml("#10b981") : XLColor.FromHtml("#ef4444");
            row++;
            rank++;
        }
        ws3.Columns().AdjustToContents();

        // ===== Sheet 4: AI Gợi Ý Bán Chéo =====
        var ws4 = workbook.Worksheets.Add("AI Gợi Ý Combo");
        ws4.Cell(1, 1).Value = "PHÂN TÍCH BÁN CHÉO (THUẬT TOÁN APRIORI)";
        ws4.Cell(1, 1).Style.Font.Bold = true;
        ws4.Cell(1, 1).Style.Font.FontSize = 14;
        ws4.Range(1, 1, 1, 5).Merge();

        ws4.Cell(3, 1).Value = "#";
        ws4.Cell(3, 2).Value = "Sản Phẩm A";
        ws4.Cell(3, 3).Value = "Sản Phẩm B";
        ws4.Cell(3, 4).Value = "Số Lần Đồng Xuất Hiện";
        ws4.Cell(3, 5).Value = "Độ Tin Cậy (Confidence)";
        ws4.Cell(3, 6).Value = "Hỗ Trợ (Support)";
        var hdr4 = ws4.Range(3, 1, 3, 6);
        hdr4.Style.Font.Bold = true;
        hdr4.Style.Fill.BackgroundColor = XLColor.FromHtml("#8b5cf6");
        hdr4.Style.Font.FontColor = XLColor.White;

        var crossSellPairs = await _analytics.GetCrossSellingPairsAsync(10);
        row = 4;
        rank = 1;
        foreach (var pair in crossSellPairs)
        {
            ws4.Cell(row, 1).Value = rank;
            ws4.Cell(row, 2).Value = pair.ProductA;
            ws4.Cell(row, 3).Value = pair.ProductB;
            ws4.Cell(row, 4).Value = pair.CoOccurrenceCount;
            ws4.Cell(row, 5).Value = $"{pair.Confidence}%";
            ws4.Cell(row, 6).Value = $"{pair.Support}%";
            row++;
            rank++;
        }
        ws4.Columns().AdjustToContents();

        // Generate file
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;

        var fileName = $"BaoCaoDoanhThu_{start:yyyyMMdd}_{end:yyyyMMdd}.xlsx";
        return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
    }
}
