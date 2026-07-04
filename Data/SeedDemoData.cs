using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SmartPOS.Models;

namespace SmartPOS.Data;

/// <summary>
/// Seeds 25 customers + 3 months of diverse demo data (orders, stock imports, promotions, activity logs).
/// Idempotent — checks if data already exists before inserting.
/// </summary>
public static class SeedDemoData
{
    public static async Task SeedAsync(IServiceProvider sp)
    {
        var context = sp.GetRequiredService<ApplicationDbContext>();
        var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();

        // Already seeded?
        if (await context.Customers.CountAsync() >= 20) return;

        var admin = await userManager.FindByEmailAsync("admin@smartpos.com");
        var staff = await userManager.FindByEmailAsync("staff@smartpos.com");
        if (admin == null || staff == null) return;

        var rng = new Random(42); // fixed seed for reproducibility
        var products = await context.Products.ToListAsync();
        var suppliers = await context.Suppliers.ToListAsync();
        if (products.Count == 0) return;

        // ══════════════════════════════════════════
        // 1. SEED 25 NEW CUSTOMERS
        // ══════════════════════════════════════════
        var newCustomers = new List<Customer>
        {
            new() { Name = "Hoàng Thị Mai", Phone = "0901111001", Address = "12 Lý Tự Trọng, Q.1, TP.HCM" },
            new() { Name = "Đỗ Quang Huy", Phone = "0901111002", Address = "45 Trần Hưng Đạo, Q.5, TP.HCM" },
            new() { Name = "Bùi Thanh Tâm", Phone = "0901111003", Address = "78 Nguyễn Trãi, Q.5, TP.HCM" },
            new() { Name = "Ngô Minh Tuấn", Phone = "0901111004", Address = "9 Võ Văn Tần, Q.3, TP.HCM" },
            new() { Name = "Phan Thị Hồng", Phone = "0901111005", Address = "23 Cách Mạng Tháng 8, Q.10, TP.HCM" },
            new() { Name = "Trịnh Văn Phúc", Phone = "0901111006", Address = "56 Điện Biên Phủ, Q.Bình Thạnh, TP.HCM" },
            new() { Name = "Lý Thị Ngọc", Phone = "0901111007", Address = "101 Lê Văn Sỹ, Q.Phú Nhuận, TP.HCM" },
            new() { Name = "Cao Đức Minh", Phone = "0901111008", Address = "34 Hoàng Văn Thụ, Q.Tân Bình, TP.HCM" },
            new() { Name = "Dương Thị Lan", Phone = "0901111009", Address = "67 Phan Đăng Lưu, Q.Phú Nhuận, TP.HCM" },
            new() { Name = "Tô Quốc Bảo", Phone = "0901111010", Address = "8 Nguyễn Đình Chiểu, Q.3, TP.HCM" },
            new() { Name = "Mai Thị Hạnh", Phone = "0901111011", Address = "15 Trường Chinh, Q.Tân Phú, TP.HCM" },
            new() { Name = "Đặng Văn Khoa", Phone = "0901111012", Address = "42 Lạc Long Quân, Q.Tân Bình, TP.HCM" },
            new() { Name = "Hà Thanh Thảo", Phone = "0901111013", Address = "200 Nguyễn Xí, Q.Bình Thạnh, TP.HCM" },
            new() { Name = "Vương Minh Đức", Phone = "0901111014", Address = "88 Bùi Viện, Q.1, TP.HCM" },
            new() { Name = "Lâm Thị Kim", Phone = "0901111015", Address = "5 Pasteur, Q.1, TP.HCM" },
            new() { Name = "Châu Quốc Anh", Phone = "0901111016", Address = "120 Hai Bà Trưng, Q.1, TP.HCM" },
            new() { Name = "Đinh Thị Yến", Phone = "0901111017", Address = "37 Sư Vạn Hạnh, Q.10, TP.HCM" },
            new() { Name = "Thái Văn Long", Phone = "0901111018", Address = "14 Nguyễn Thị Minh Khai, Q.1, TP.HCM" },
            new() { Name = "Huỳnh Thị Mỹ", Phone = "0901111019", Address = "63 Lê Hồng Phong, Q.10, TP.HCM" },
            new() { Name = "Trương Quang Vinh", Phone = "0901111020", Address = "99 Xô Viết Nghệ Tĩnh, Q.Bình Thạnh, TP.HCM" },
            new() { Name = "Kiều Thanh Nga", Phone = "0901111021", Address = "28 Nguyễn Văn Trỗi, Q.Phú Nhuận, TP.HCM" },
            new() { Name = "Lưu Đình Phong", Phone = "0901111022", Address = "51 Tôn Đức Thắng, Q.1, TP.HCM" },
            new() { Name = "Quách Thị Diệu", Phone = "0901111023", Address = "73 Trần Quốc Thảo, Q.3, TP.HCM" },
            new() { Name = "Tạ Minh Trí", Phone = "0901111024", Address = "16 Nam Kỳ Khởi Nghĩa, Q.1, TP.HCM" },
            new() { Name = "Ung Thị Thanh", Phone = "0901111025", Address = "44 Phạm Ngọc Thạch, Q.3, TP.HCM" },
        };

        // Only add customers whose phone doesn't already exist
        var existingPhones = await context.Customers.Select(c => c.Phone).ToListAsync();
        var customersToAdd = newCustomers.Where(c => !existingPhones.Contains(c.Phone)).ToList();
        context.Customers.AddRange(customersToAdd);
        await context.SaveChangesAsync();

        // Reload all customers
        var allCustomers = await context.Customers.ToListAsync();

        // ══════════════════════════════════════════
        // 2. SEED PROMOTIONS (3 months of campaigns)
        // ══════════════════════════════════════════
        if (!await context.Promotions.AnyAsync())
        {
            var promos = new List<Promotion>
            {
                new() { Name = "Khai Trương Tháng 3", Description = "Giảm 10% toàn bộ đơn hàng nhân dịp khai trương", DiscountType = "Percentage", DiscountValue = 10, MinOrderAmount = 50000, MaxDiscountAmount = 30000, StartDate = new DateTime(2026,3,1), EndDate = new DateTime(2026,3,15), IsActive = false },
                new() { Name = "Flash Sale Cuối Tháng 3", Description = "Giảm 20K cho đơn từ 100K", DiscountType = "FixedAmount", DiscountValue = 20000, MinOrderAmount = 100000, MaxDiscountAmount = 0, StartDate = new DateTime(2026,3,25), EndDate = new DateTime(2026,3,31), IsActive = false },
                new() { Name = "Ưu Đãi Tháng 4", Description = "Giảm 15% đơn từ 200K, tối đa 50K", DiscountType = "Percentage", DiscountValue = 15, MinOrderAmount = 200000, MaxDiscountAmount = 50000, StartDate = new DateTime(2026,4,1), EndDate = new DateTime(2026,4,30), IsActive = false },
                new() { Name = "Mùa Hè Sảng Khoái", Description = "Giảm 5% toàn đơn, không giới hạn", DiscountType = "Percentage", DiscountValue = 5, MinOrderAmount = 0, MaxDiscountAmount = 0, StartDate = new DateTime(2026,5,1), EndDate = new DateTime(2026,5,31), IsActive = true },
                new() { Name = "Khách VIP Tháng 5", Description = "Giảm 30K cho đơn từ 150K", DiscountType = "FixedAmount", DiscountValue = 30000, MinOrderAmount = 150000, MaxDiscountAmount = 0, StartDate = new DateTime(2026,5,15), EndDate = new DateTime(2026,6,15), IsActive = true },
            };
            context.Promotions.AddRange(promos);
            await context.SaveChangesAsync();
        }

        // ══════════════════════════════════════════
        // 3. SEED STOCK IMPORTS (spread across 3 months)
        // ══════════════════════════════════════════
        if (!await context.StockImports.AnyAsync())
        {
            var imports = new List<StockImport>();
            var importDates = new[] {
                new DateTime(2026,3,1), new DateTime(2026,3,10), new DateTime(2026,3,20),
                new DateTime(2026,4,1), new DateTime(2026,4,15), new DateTime(2026,4,28),
                new DateTime(2026,5,1), new DateTime(2026,5,12), new DateTime(2026,5,22),
            };

            foreach (var date in importDates)
            {
                // Import 5-10 random products each time
                var count = rng.Next(5, 11);
                var picked = products.OrderBy(_ => rng.Next()).Take(count).ToList();
                var supplier = suppliers.Count > 0 ? suppliers[rng.Next(suppliers.Count)] : null;
                var user = date.Day % 2 == 0 ? admin : staff;

                foreach (var p in picked)
                {
                    var qty = rng.Next(10, 51);
                    imports.Add(new StockImport
                    {
                        ProductId = p.Id,
                        Quantity = qty,
                        CostPrice = p.CostPrice,
                        SupplierId = supplier?.Id,
                        Supplier = supplier?.Name,
                        Note = $"Nhập hàng đợt {date:dd/MM}",
                        ImportDate = date.AddHours(rng.Next(8, 17)).AddMinutes(rng.Next(0, 60)),
                        UserId = user!.Id
                    });
                }
            }
            context.StockImports.AddRange(imports);
            await context.SaveChangesAsync();
        }

        // ══════════════════════════════════════════
        // 4. SEED ORDERS (diverse, 3 months)
        // ══════════════════════════════════════════
        if (await context.Orders.CountAsync() < 10)
        {
            var paymentMethods = new[] { "Cash", "Cash", "Cash", "BankTransfer", "BankTransfer", "Card" };
            var users = new[] { admin!, staff! };

            // Generate ~180 orders over 3 months (about 2/day)
            var startDate = new DateTime(2026, 3, 1);
            var endDate = new DateTime(2026, 5, 26);
            var totalDays = (endDate - startDate).Days;

            var orders = new List<Order>();
            var allDetails = new List<OrderDetail>();
            int ordersCreated = 0;

            for (int day = 0; day < totalDays; day++)
            {
                var currentDate = startDate.AddDays(day);
                // Weekends get more orders, weekdays fewer
                bool isWeekend = currentDate.DayOfWeek == DayOfWeek.Saturday || currentDate.DayOfWeek == DayOfWeek.Sunday;
                int ordersToday = isWeekend ? rng.Next(3, 6) : rng.Next(1, 4);

                // May has more traffic (trend growth)
                if (currentDate.Month == 5) ordersToday += rng.Next(0, 2);

                for (int o = 0; o < ordersToday; o++)
                {
                    var user = users[rng.Next(users.Length)];
                    // 70% of orders have a customer, 30% are walk-ins
                    Customer? cust = rng.NextDouble() < 0.7 ? allCustomers[rng.Next(allCustomers.Count)] : null;

                    // Pick 1-5 products
                    int itemCount = rng.Next(1, 6);
                    var orderProducts = products.OrderBy(_ => rng.Next()).Take(itemCount).ToList();

                    decimal subtotal = 0;
                    var details = new List<OrderDetail>();

                    foreach (var p in orderProducts)
                    {
                        int qty = rng.Next(1, 4);
                        var detail = new OrderDetail
                        {
                            ProductId = p.Id,
                            Quantity = qty,
                            UnitPrice = p.Price,
                            CostPrice = p.CostPrice
                        };
                        details.Add(detail);
                        subtotal += p.Price * qty;
                    }

                    // Loyalty discount (occasional — 20% of customer orders)
                    decimal discountAmt = 0;
                    decimal pointsUsed = 0;
                    if (cust != null && cust.LoyaltyPoints >= 10 && rng.NextDouble() < 0.2)
                    {
                        pointsUsed = Math.Min(cust.LoyaltyPoints, Math.Floor(subtotal / 100m));
                        pointsUsed = Math.Min(pointsUsed, 50); // cap at 50 points
                        discountAmt = pointsUsed * 100;
                        cust.LoyaltyPoints -= pointsUsed;
                    }

                    decimal finalTotal = subtotal - discountAmt;
                    decimal pointsEarned = Math.Floor(finalTotal / 10000m);

                    if (cust != null) cust.LoyaltyPoints += pointsEarned;

                    var pm = paymentMethods[rng.Next(paymentMethods.Length)];
                    decimal received = pm == "Cash"
                        ? Math.Ceiling(finalTotal / 10000m) * 10000m  // round up to nearest 10K
                        : finalTotal;

                    // ~5% cancelled orders
                    var status = rng.NextDouble() < 0.05 ? "Cancelled" : "Completed";

                    var orderDate = currentDate
                        .AddHours(rng.Next(7, 21))
                        .AddMinutes(rng.Next(0, 60));

                    var order = new Order
                    {
                        OrderDate = orderDate,
                        TotalAmount = finalTotal,
                        DiscountAmount = discountAmt,
                        PointsUsed = pointsUsed,
                        PointsEarned = status == "Cancelled" ? 0 : pointsEarned,
                        PaymentMethod = pm,
                        AmountReceived = received,
                        Status = status,
                        CustomerId = cust?.Id,
                        UserId = user.Id,
                    };

                    orders.Add(order);
                    allDetails.Add(null!); // placeholder — we'll link after save
                    // Store details temporarily mapped to order index
                    order.OrderDetails = details;
                    ordersCreated++;
                }
            }

            // Batch insert
            context.Orders.AddRange(orders);
            await context.SaveChangesAsync();

            // Update customer loyalty points
            context.Customers.UpdateRange(allCustomers);
            await context.SaveChangesAsync();
        }

        // ══════════════════════════════════════════
        // 5. SEED ACTIVITY LOGS
        // ══════════════════════════════════════════
        if (!await context.ActivityLogs.AnyAsync())
        {
            var logs = new List<ActivityLog>();
            var recentOrders = await context.Orders.OrderByDescending(o => o.OrderDate).Take(30).ToListAsync();

            foreach (var order in recentOrders)
            {
                logs.Add(new ActivityLog
                {
                    Action = order.Status == "Cancelled" ? "CancelOrder" : "CreateOrder",
                    Description = $"Tạo đơn hàng #{order.Id} — {order.TotalAmount:N0}₫ ({order.PaymentMethod})",
                    EntityType = "Order",
                    EntityId = order.Id,
                    UserId = order.UserId,
                    Timestamp = order.OrderDate
                });
            }

            var recentImports = await context.StockImports.OrderByDescending(s => s.ImportDate).Take(15).ToListAsync();
            foreach (var si in recentImports)
            {
                logs.Add(new ActivityLog
                {
                    Action = "StockImport",
                    Description = $"Nhập kho {si.Quantity} x sản phẩm #{si.ProductId}",
                    EntityType = "StockImport",
                    EntityId = si.Id,
                    UserId = si.UserId,
                    Timestamp = si.ImportDate
                });
            }

            context.ActivityLogs.AddRange(logs);
            await context.SaveChangesAsync();
        }

        // ══════════════════════════════════════════
        // 6. Adjust stock to create realistic alerts
        // ══════════════════════════════════════════
        var productsToAdjust = await context.Products.ToListAsync();
        // Make ~5 products low stock, ~3 out of stock for alerts demo
        var lowStockTargets = productsToAdjust.OrderBy(_ => rng.Next()).Take(5).ToList();
        foreach (var p in lowStockTargets)
            p.StockQuantity = rng.Next(1, 8);

        var outOfStockTargets = productsToAdjust.OrderBy(_ => rng.Next()).Take(3).ToList();
        foreach (var p in outOfStockTargets)
            p.StockQuantity = 0;

        await context.SaveChangesAsync();
    }
}
