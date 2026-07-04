using SmartPOS.Models;
using SmartPOS.Repositories;

namespace SmartPOS.Services;

/// <summary>
/// Dịch vụ phân tích dữ liệu thông minh (AI & Data Mining).
/// Bao gồm:
///   1) Thuật toán Apriori — tìm cặp sản phẩm bán chéo (Cross-selling)
///   2) Hồi quy tuyến tính (Linear Regression) — dự báo doanh thu
/// </summary>
public interface IAnalyticsService
{
    /// <summary>
    /// Tìm các cặp sản phẩm thường xuyên được mua cùng nhau (Cross-selling).
    /// Sử dụng thuật toán lấy cảm hứng từ Apriori: đếm tần suất đồng xuất hiện
    /// của từng cặp 2 sản phẩm trong các đơn hàng đã hoàn thành.
    /// </summary>
    /// <param name="topN">Số cặp sản phẩm trả về (mặc định 5)</param>
    /// <returns>Danh sách các cặp sản phẩm gợi ý kèm chỉ số Support và Confidence</returns>
    Task<List<ProductPairSuggestion>> GetCrossSellingPairsAsync(int topN = 5);

    /// <summary>
    /// Dự báo doanh thu tương lai bằng thuật toán Hồi quy Tuyến tính (Linear Regression).
    /// Lấy dữ liệu doanh thu N ngày gần nhất, tính hệ số β₀ (intercept) và β₁ (slope),
    /// từ đó ngoại suy doanh thu cho các ngày sắp tới.
    /// </summary>
    /// <param name="historyDays">Số ngày lịch sử để phân tích (mặc định 30)</param>
    /// <param name="forecastDays">Số ngày dự báo tương lai (mặc định 7)</param>
    /// <returns>Kết quả dự báo bao gồm dữ liệu thực tế, đường trend và dự báo</returns>
    Task<RevenueForecastResult> GetRevenueForecastAsync(int historyDays = 30, int forecastDays = 7);
}

/// <summary>
/// Kết quả gợi ý cặp sản phẩm bán chéo (Cross-selling pair).
/// </summary>
public class ProductPairSuggestion
{
    /// <summary>Tên sản phẩm A</summary>
    public string ProductA { get; set; } = string.Empty;

    /// <summary>Tên sản phẩm B</summary>
    public string ProductB { get; set; } = string.Empty;

    /// <summary>Hình ảnh sản phẩm A</summary>
    public string? ImageA { get; set; }

    /// <summary>Hình ảnh sản phẩm B</summary>
    public string? ImageB { get; set; }

    /// <summary>
    /// Support: tỷ lệ đơn hàng chứa cả 2 sản phẩm / tổng đơn hàng.
    /// Ví dụ: 0.15 = 15% đơn hàng có cả A và B.
    /// </summary>
    public double Support { get; set; }

    /// <summary>
    /// Confidence (A → B): tỷ lệ đơn hàng chứa cả A và B / đơn hàng chứa A.
    /// Ví dụ: 0.75 = 75% khách mua A cũng mua B.
    /// </summary>
    public double Confidence { get; set; }

    /// <summary>Số đơn hàng xuất hiện đồng thời cả A và B</summary>
    public int CoOccurrenceCount { get; set; }
}

/// <summary>
/// Kết quả dự báo doanh thu bằng Linear Regression.
/// </summary>
public class RevenueForecastResult
{
    /// <summary>Nhãn ngày (dd/MM) cho cả lịch sử và dự báo</summary>
    public List<string> Labels { get; set; } = new();

    /// <summary>Doanh thu thực tế theo ngày (null cho ngày dự báo)</summary>
    public List<decimal?> ActualRevenue { get; set; } = new();

    /// <summary>Đường xu hướng (Trend line) từ hồi quy tuyến tính</summary>
    public List<decimal> TrendLine { get; set; } = new();

    /// <summary>Doanh thu dự báo cho tương lai (null cho ngày lịch sử)</summary>
    public List<decimal?> ForecastRevenue { get; set; } = new();

    /// <summary>Hệ số góc β₁ (slope) — cho biết xu hướng tăng/giảm mỗi ngày</summary>
    public double Slope { get; set; }

    /// <summary>Tung độ gốc β₀ (intercept)</summary>
    public double Intercept { get; set; }

    /// <summary>Hệ số xác định R² — đánh giá độ chính xác mô hình (0–1)</summary>
    public double RSquared { get; set; }

    /// <summary>Doanh thu trung bình dự báo cho giai đoạn tới</summary>
    public decimal AvgForecastRevenue { get; set; }

    /// <summary>Xu hướng: "Tăng", "Giảm", hoặc "Ổn định"</summary>
    public string Trend { get; set; } = "Ổn định";
}

public class AnalyticsService : IAnalyticsService
{
    private readonly IUnitOfWork _unitOfWork;

    public AnalyticsService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    // ═══════════════════════════════════════════════════════════════
    // 1. THUẬT TOÁN APRIORI — GỢI Ý BÁN CHÉO (Cross-selling)
    // ═══════════════════════════════════════════════════════════════

    public async Task<List<ProductPairSuggestion>> GetCrossSellingPairsAsync(int topN = 5)
    {
        // Bước 1: Lấy tất cả chi tiết đơn hàng đã hoàn thành
        var allOrders = await _unitOfWork.Orders.GetAllAsync();
        var completedOrderIds = allOrders
            .Where(o => o.Status == "Completed")
            .Select(o => o.Id)
            .ToHashSet();

        var allDetails = await _unitOfWork.OrderDetails.GetAllAsync();
        var completedDetails = allDetails
            .Where(od => completedOrderIds.Contains(od.OrderId))
            .ToList();

        // Bước 2: Nhóm sản phẩm theo đơn hàng (Transaction / Basket)
        // Mỗi "giỏ hàng" là tập các ProductId trong 1 đơn hàng
        var baskets = completedDetails
            .GroupBy(od => od.OrderId)
            .Select(g => g.Select(od => od.ProductId).Distinct().ToList())
            .Where(b => b.Count >= 2) // Chỉ xét giỏ có ≥ 2 sản phẩm
            .ToList();

        if (!baskets.Any())
            return new List<ProductPairSuggestion>();

        int totalBaskets = baskets.Count;

        // Bước 3: Đếm tần suất đơn lẻ (support đơn) và tần suất đồng xuất hiện (cặp)
        var singleCount = new Dictionary<int, int>();  // ProductId → số giỏ chứa nó
        var pairCount = new Dictionary<(int, int), int>(); // (A, B) → số giỏ chứa cả A và B

        foreach (var basket in baskets)
        {
            // Đếm support đơn
            foreach (var pid in basket)
            {
                singleCount.TryGetValue(pid, out int cnt);
                singleCount[pid] = cnt + 1;
            }

            // Đếm cặp đồng xuất hiện (kết hợp C(n,2))
            var sorted = basket.OrderBy(x => x).ToList();
            for (int i = 0; i < sorted.Count; i++)
            {
                for (int j = i + 1; j < sorted.Count; j++)
                {
                    var key = (sorted[i], sorted[j]);
                    pairCount.TryGetValue(key, out int cnt);
                    pairCount[key] = cnt + 1;
                }
            }
        }

        // Bước 4: Tính Support và Confidence cho từng cặp,
        //          sắp xếp theo Confidence giảm dần, lấy top N
        var allProducts = await _unitOfWork.Products.GetAllAsync();
        var productMap = allProducts.ToDictionary(p => p.Id, p => p);

        var results = pairCount
            .Where(kv => kv.Value >= 2) // Lọc cặp xuất hiện ≥ 2 lần (tránh nhiễu)
            .Select(kv =>
            {
                int pidA = kv.Key.Item1;
                int pidB = kv.Key.Item2;
                int coCount = kv.Value;

                double support = (double)coCount / totalBaskets;
                double confidenceAtoB = singleCount.ContainsKey(pidA) ? (double)coCount / singleCount[pidA] : 0;
                double confidenceBtoA = singleCount.ContainsKey(pidB) ? (double)coCount / singleCount[pidB] : 0;
                // Lấy confidence lớn nhất trong 2 chiều
                double maxConfidence = Math.Max(confidenceAtoB, confidenceBtoA);

                productMap.TryGetValue(pidA, out var prodA);
                productMap.TryGetValue(pidB, out var prodB);

                return new ProductPairSuggestion
                {
                    ProductA = prodA?.Name ?? $"SP #{pidA}",
                    ProductB = prodB?.Name ?? $"SP #{pidB}",
                    ImageA = prodA?.ImageUrl,
                    ImageB = prodB?.ImageUrl,
                    Support = Math.Round(support * 100, 1),
                    Confidence = Math.Round(maxConfidence * 100, 1),
                    CoOccurrenceCount = coCount
                };
            })
            .OrderByDescending(x => x.Confidence)
            .ThenByDescending(x => x.CoOccurrenceCount)
            .Take(topN)
            .ToList();

        return results;
    }

    // ═══════════════════════════════════════════════════════════════
    // 2. HỒI QUY TUYẾN TÍNH (Linear Regression) — DỰ BÁO DOANH THU
    // ═══════════════════════════════════════════════════════════════

    public async Task<RevenueForecastResult> GetRevenueForecastAsync(int historyDays = 30, int forecastDays = 7)
    {
        var today = DateTime.Today;
        var startDate = today.AddDays(-(historyDays - 1));

        // Bước 1: Lấy doanh thu thực tế theo từng ngày
        var allOrders = await _unitOfWork.Orders.GetAllAsync();
        var completedOrders = allOrders
            .Where(o => o.Status == "Completed" && o.OrderDate.Date >= startDate && o.OrderDate.Date <= today)
            .ToList();

        // Tạo mảng doanh thu theo ngày (x = thứ tự ngày, y = doanh thu)
        var days = Enumerable.Range(0, historyDays)
            .Select(i => startDate.AddDays(i))
            .ToList();

        var dailyRevenue = days.Select(day =>
            completedOrders
                .Where(o => o.OrderDate.Date == day)
                .Sum(o => o.TotalAmount)
        ).ToList();

        // Bước 2: Áp dụng công thức Hồi quy Tuyến tính
        // Phương trình: ŷ = β₀ + β₁·x
        //
        // Công thức (Ordinary Least Squares):
        //   β₁ = (n·Σ(xi·yi) - Σxi·Σyi) / (n·Σ(xi²) - (Σxi)²)
        //   β₀ = ȳ - β₁·x̄
        //
        int n = historyDays;
        double[] x = new double[n]; // x = thứ tự ngày (0, 1, 2, ...)
        double[] y = new double[n]; // y = doanh thu ngày đó

        for (int i = 0; i < n; i++)
        {
            x[i] = i;
            y[i] = (double)dailyRevenue[i];
        }

        double sumX = x.Sum();
        double sumY = y.Sum();
        double sumXY = 0, sumX2 = 0, sumY2 = 0;

        for (int i = 0; i < n; i++)
        {
            sumXY += x[i] * y[i];
            sumX2 += x[i] * x[i];
            sumY2 += y[i] * y[i];
        }

        double meanX = sumX / n;
        double meanY = sumY / n;

        // Tính β₁ (slope) và β₀ (intercept)
        double denominator = n * sumX2 - sumX * sumX;
        double slope = denominator != 0 ? (n * sumXY - sumX * sumY) / denominator : 0;
        double intercept = meanY - slope * meanX;

        // Bước 3: Tính R² (Coefficient of Determination)
        // R² = 1 - SS_res / SS_tot
        double ssTot = 0, ssRes = 0;
        for (int i = 0; i < n; i++)
        {
            double yPred = intercept + slope * x[i];
            ssTot += (y[i] - meanY) * (y[i] - meanY);
            ssRes += (y[i] - yPred) * (y[i] - yPred);
        }
        double rSquared = ssTot > 0 ? 1.0 - ssRes / ssTot : 0;

        // Bước 4: Tạo kết quả
        var result = new RevenueForecastResult
        {
            Slope = Math.Round(slope, 2),
            Intercept = Math.Round(intercept, 2),
            RSquared = Math.Round(rSquared, 4)
        };

        // Nhãn + dữ liệu thực tế + trend line cho giai đoạn lịch sử
        for (int i = 0; i < n; i++)
        {
            result.Labels.Add(days[i].ToString("dd/MM"));
            result.ActualRevenue.Add(dailyRevenue[i]);
            result.TrendLine.Add(Math.Max(0, (decimal)(intercept + slope * i)));
            result.ForecastRevenue.Add(null); // Chưa có dự báo cho quá khứ
        }

        // Nhãn + dự báo cho giai đoạn tương lai
        decimal forecastSum = 0;
        for (int i = 0; i < forecastDays; i++)
        {
            int dayIndex = n + i;
            var futureDate = today.AddDays(i + 1);
            decimal predicted = Math.Max(0, (decimal)(intercept + slope * dayIndex));

            result.Labels.Add(futureDate.ToString("dd/MM"));
            result.ActualRevenue.Add(null);  // Chưa có thực tế
            result.TrendLine.Add(predicted);
            result.ForecastRevenue.Add(predicted);
            forecastSum += predicted;
        }

        result.AvgForecastRevenue = forecastDays > 0 ? Math.Round(forecastSum / forecastDays, 0) : 0;

        // Xác định xu hướng
        if (slope > 1000) result.Trend = "Tăng mạnh";
        else if (slope > 0) result.Trend = "Tăng nhẹ";
        else if (slope < -1000) result.Trend = "Giảm mạnh";
        else if (slope < 0) result.Trend = "Giảm nhẹ";
        else result.Trend = "Ổn định";

        return result;
    }
}
