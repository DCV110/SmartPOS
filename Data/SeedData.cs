using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SmartPOS.Models;

namespace SmartPOS.Data;

public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider serviceProvider)
    {
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var context = serviceProvider.GetRequiredService<ApplicationDbContext>();

        // ---- 1. Seed Roles ----
        string[] roles = { "Admin", "Staff" };
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        // ---- 2. Seed Admin User ----
        var adminEmail = "admin@smartpos.com";
        if (await userManager.FindByEmailAsync(adminEmail) == null)
        {
            var adminUser = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                FullName = "System Admin",
                EmailConfirmed = true
            };
            var result = await userManager.CreateAsync(adminUser, "Admin@123");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(adminUser, "Admin");
            }
        }

        // ---- 3. Seed Staff User ----
        var staffEmail = "staff@smartpos.com";
        if (await userManager.FindByEmailAsync(staffEmail) == null)
        {
            var staffUser = new ApplicationUser
            {
                UserName = staffEmail,
                Email = staffEmail,
                FullName = "Nhân Viên Demo",
                EmailConfirmed = true
            };
            var result = await userManager.CreateAsync(staffUser, "Staff@123");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(staffUser, "Staff");
            }
        }

        // ---- 4. Seed Categories ----
        if (!await context.Categories.AnyAsync())
        {
            var categories = new List<Category>
            {
                new() { Name = "Cà Phê", Description = "Các loại cà phê truyền thống và hiện đại" },
                new() { Name = "Trà", Description = "Trà sữa, trà trái cây, trà đá" },
                new() { Name = "Nước Ép", Description = "Nước ép trái cây tươi" },
                new() { Name = "Bánh Ngọt", Description = "Bánh mì, bánh ngọt, croissant" },
                new() { Name = "Topping", Description = "Topping thêm cho đồ uống" },
                new() { Name = "Dầu Ăn & Gia Vị", Description = "Dầu ăn, nước mắm, nước tương, gia vị nấu ăn" },
                new() { Name = "Mì & Thực Phẩm Khô", Description = "Mì gói, gạo, bún khô, phở khô, miến" },
                new() { Name = "Sữa & Đồ Uống", Description = "Sữa tươi, sữa đặc, nước ngọt, nước suối, bia" },
                new() { Name = "Đồ Gia Dụng", Description = "Giấy vệ sinh, khăn giấy, nước rửa chén" },
                new() { Name = "Đồ Dùng Cá Nhân", Description = "Xà phòng, bàn chải, kem đánh răng, sữa tắm, dầu gội" },
                new() { Name = "Snack & Hạt", Description = "Snack khoai tây, hạt hướng dương, bánh tráng trộn" },
                new() { Name = "Thực Phẩm Tươi", Description = "Trứng, rau củ, thực phẩm tươi sống" }
            };
            context.Categories.AddRange(categories);
            await context.SaveChangesAsync();
        }

        // ---- 4b. Seed new categories if only old ones exist ----
        var newCategoryNames = new[]
        {
            ("Dầu Ăn & Gia Vị", "Dầu ăn, nước mắm, nước tương, gia vị nấu ăn"),
            ("Mì & Thực Phẩm Khô", "Mì gói, gạo, bún khô, phở khô, miến"),
            ("Sữa & Đồ Uống", "Sữa tươi, sữa đặc, nước ngọt, nước suối, bia"),
            ("Đồ Gia Dụng", "Giấy vệ sinh, khăn giấy, nước rửa chén"),
            ("Đồ Dùng Cá Nhân", "Xà phòng, bàn chải, kem đánh răng, sữa tắm, dầu gội"),
            ("Snack & Hạt", "Snack khoai tây, hạt hướng dương, bánh tráng trộn"),
            ("Thực Phẩm Tươi", "Trứng, rau củ, thực phẩm tươi sống")
        };

        foreach (var (name, desc) in newCategoryNames)
        {
            if (!await context.Categories.AnyAsync(c => c.Name == name))
            {
                context.Categories.Add(new Category { Name = name, Description = desc });
            }
        }
        await context.SaveChangesAsync();

        // ---- 5. Seed Products ----
        if (!await context.Products.AnyAsync())
        {
            var cats = await context.Categories.ToListAsync();
            var caPheCat = cats.First(c => c.Name == "Cà Phê");
            var traCat = cats.First(c => c.Name == "Trà");
            var nuocEpCat = cats.First(c => c.Name == "Nước Ép");
            var banhCat = cats.First(c => c.Name == "Bánh Ngọt");
            var toppingCat = cats.First(c => c.Name == "Topping");

            var products = new List<Product>
            {
                // Cà Phê
                new() { Name = "Cà Phê Đen Đá", Price = 25000, CostPrice = 8000, StockQuantity = 100, CategoryId = caPheCat.Id, ImageUrl = "/uploads/products/ca_phe_den.png" },
                new() { Name = "Cà Phê Sữa Đá", Price = 29000, CostPrice = 10000, StockQuantity = 100, CategoryId = caPheCat.Id, ImageUrl = "/uploads/products/ca_phe_sua.png" },
                new() { Name = "Bạc Xỉu", Price = 32000, CostPrice = 12000, StockQuantity = 80, CategoryId = caPheCat.Id, ImageUrl = "/uploads/products/bac_xiu.png" },
                new() { Name = "Cappuccino", Price = 45000, CostPrice = 18000, StockQuantity = 60, CategoryId = caPheCat.Id, ImageUrl = "/uploads/products/cappuccino.png" },
                new() { Name = "Latte", Price = 49000, CostPrice = 20000, StockQuantity = 60, CategoryId = caPheCat.Id, ImageUrl = "/uploads/products/latte.png" },

                // Trà
                new() { Name = "Trà Sữa Trân Châu", Price = 35000, CostPrice = 12000, StockQuantity = 80, CategoryId = traCat.Id, ImageUrl = "/uploads/products/tra_sua_tran_chau.png" },
                new() { Name = "Trà Đào Cam Sả", Price = 39000, CostPrice = 15000, StockQuantity = 70, CategoryId = traCat.Id, ImageUrl = "/uploads/products/tra_dao_cam_sa.png" },
                new() { Name = "Trà Matcha Latte", Price = 45000, CostPrice = 20000, StockQuantity = 50, CategoryId = traCat.Id, ImageUrl = "/uploads/products/matcha_latte.png" },

                // Nước Ép
                new() { Name = "Nước Ép Cam", Price = 30000, CostPrice = 10000, StockQuantity = 50, CategoryId = nuocEpCat.Id, ImageUrl = "/uploads/products/nuoc_ep_cam.png" },
                new() { Name = "Nước Ép Dưa Hấu", Price = 28000, CostPrice = 8000, StockQuantity = 50, CategoryId = nuocEpCat.Id, ImageUrl = "/uploads/products/nuoc_ep_dua_hau.png" },
                new() { Name = "Sinh Tố Bơ", Price = 35000, CostPrice = 12000, StockQuantity = 40, CategoryId = nuocEpCat.Id, ImageUrl = "/uploads/products/sinh_to_bo.png" },

                // Bánh Ngọt
                new() { Name = "Croissant Bơ", Price = 25000, CostPrice = 10000, StockQuantity = 30, CategoryId = banhCat.Id, ImageUrl = "/uploads/products/croissant_bo.png" },
                new() { Name = "Bánh Tiramisu", Price = 45000, CostPrice = 18000, StockQuantity = 20, CategoryId = banhCat.Id, ImageUrl = "/uploads/products/banh_tiramisu.png" },

                // Topping
                new() { Name = "Trân Châu Đen", Price = 10000, CostPrice = 3000, StockQuantity = 200, CategoryId = toppingCat.Id, ImageUrl = "/uploads/products/tran_chau_den.png" },
                new() { Name = "Thạch Dừa", Price = 8000, CostPrice = 2500, StockQuantity = 200, CategoryId = toppingCat.Id, ImageUrl = "/uploads/products/thach_dua.png" }
            };
            context.Products.AddRange(products);
            await context.SaveChangesAsync();
        }

        // ---- 5b. Seed 35 new products (if they don't exist) ----
        await SeedNewProductsAsync(context);

        // ---- 6. Seed Customers ----
        if (!await context.Customers.AnyAsync())
        {
            var customers = new List<Customer>
            {
                new() { Name = "Nguyễn Văn An", Phone = "0901234567", Address = "123 Nguyễn Huệ, Q.1, TP.HCM", LoyaltyPoints = 150 },
                new() { Name = "Trần Thị Bình", Phone = "0912345678", Address = "456 Lê Lợi, Q.3, TP.HCM", LoyaltyPoints = 320 },
                new() { Name = "Phạm Minh Châu", Phone = "0923456789", Address = "789 Hai Bà Trưng, Q.5, TP.HCM", LoyaltyPoints = 75 },
                new() { Name = "Lê Hoàng Dũng", Phone = "0934567890", Address = "12 Đinh Tiên Hoàng, Q.Bình Thạnh, TP.HCM", LoyaltyPoints = 500 },
                new() { Name = "Vũ Ngọc Linh", Phone = "0945678901", Address = "34 Phan Xích Long, Q.Phú Nhuận, TP.HCM", LoyaltyPoints = 210 }
            };
            context.Customers.AddRange(customers);
            await context.SaveChangesAsync();
        }

        // ---- 6b. Seed Suppliers ----
        if (!await context.Suppliers.AnyAsync())
        {
            var suppliers = new List<Supplier>
            {
                new() { Name = "Công Ty TNHH Cà Phê Trung Nguyên", Phone = "028 3930 5798", Email = "info@trungnguyen.com.vn", Address = "82 Bùi Thị Xuân, P. Bến Thành, Q.1, TP.HCM", Note = "Nhà cung cấp cà phê hạt rang xay, cà phê hòa tan", IsActive = true },
                new() { Name = "Đại Lý Trà Phúc Long", Phone = "028 3822 6233", Email = "sales@phuclong.com.vn", Address = "123 Lê Thánh Tôn, Q.1, TP.HCM", Note = "Cung cấp trà lá, matcha, nguyên liệu trà sữa", IsActive = true },
                new() { Name = "NCC Trái Cây Sạch Đà Lạt", Phone = "0263 352 8899", Email = "traicay@dalat.vn", Address = "45 Phan Đình Phùng, Đà Lạt, Lâm Đồng", Note = "Trái cây tươi: cam, dưa hấu, bơ, đào...", IsActive = true },
                new() { Name = "Tiệm Bánh Paris Baguette", Phone = "028 3827 1234", Email = "order@parisbaguette.vn", Address = "215 Hai Bà Trưng, Q.3, TP.HCM", Note = "Cung cấp bánh ngọt, croissant, bánh mì Âu", IsActive = true },
                new() { Name = "Công Ty Topping & Syrup Việt", Phone = "028 3856 7890", Email = "info@toppingviet.com", Address = "789 Nguyễn Văn Cừ, Q.5, TP.HCM", Note = "Trân châu, thạch dừa, syrup các loại", IsActive = true }
            };
            context.Suppliers.AddRange(suppliers);
            await context.SaveChangesAsync();
        }

        // ---- 7. Fix broken images for existing products ----
        var existingProducts = await context.Products.ToListAsync();
        var imageMap = new Dictionary<string, string>
        {
            { "Cà Phê Đen Đá", "/uploads/products/ca_phe_den.png" },
            { "Cà Phê Sữa Đá", "/uploads/products/ca_phe_sua.png" },
            { "Bạc Xỉu", "/uploads/products/bac_xiu.png" },
            { "Cappuccino", "/uploads/products/cappuccino.png" },
            { "Latte", "/uploads/products/latte.png" },
            { "Trà Sữa Trân Châu", "/uploads/products/tra_sua_tran_chau.png" },
            { "Trà Đào Cam Sả", "/uploads/products/tra_dao_cam_sa.png" },
            { "Trà Matcha Latte", "/uploads/products/matcha_latte.png" },
            { "Nước Ép Cam", "/uploads/products/nuoc_ep_cam.png" },
            { "Nước Ép Dưa Hấu", "/uploads/products/nuoc_ep_dua_hau.png" },
            { "Sinh Tố Bơ", "/uploads/products/sinh_to_bo.png" },
            { "Croissant Bơ", "/uploads/products/croissant_bo.png" },
            { "Bánh Tiramisu", "/uploads/products/banh_tiramisu.png" },
            { "Trân Châu Đen", "/uploads/products/tran_chau_den.png" },
            { "Thạch Dừa", "/uploads/products/thach_dua.png" },
        };

        bool imagesUpdated = false;
        foreach (var product in existingProducts)
        {
            if (imageMap.TryGetValue(product.Name, out var newUrl))
            {
                // Fix if image is broken URL, external URL, or empty
                if (string.IsNullOrEmpty(product.ImageUrl) ||
                    product.ImageUrl.Contains("unsplash.com") ||
                    product.ImageUrl.Contains("picsum.photos"))
                {
                    product.ImageUrl = newUrl;
                    imagesUpdated = true;
                }
            }
        }
        if (imagesUpdated) await context.SaveChangesAsync();

        // ---- 8. Set loyalty points for existing customers (if still 0) ----
        var existingCustomers = await context.Customers.ToListAsync();
        var pointsMap = new Dictionary<string, decimal>
        {
            { "0901234567", 150 },
            { "0912345678", 320 },
            { "0923456789", 75 },
            { "0934567890", 500 },
            { "0945678901", 210 },
        };

        bool pointsUpdated = false;
        foreach (var customer in existingCustomers)
        {
            if (customer.LoyaltyPoints == 0 && customer.Phone != null && pointsMap.TryGetValue(customer.Phone, out var pts))
            {
                customer.LoyaltyPoints = pts;
                pointsUpdated = true;
            }
        }
        if (pointsUpdated) await context.SaveChangesAsync();

        // ---- 9. Fix CostPrice for existing products (if still 0) ----
        var productsToFixCost = await context.Products.Where(p => p.CostPrice == 0 && p.Price > 0).ToListAsync();
        if (productsToFixCost.Any())
        {
            foreach (var product in productsToFixCost)
            {
                // Default cost price = 40% of selling price (reasonable margin for F&B)
                product.CostPrice = Math.Round(product.Price * 0.4m, 0);
            }
            await context.SaveChangesAsync();
        }

        // ---- 10. Fix CostPrice for existing OrderDetails (if still 0) ----
        var detailsToFix = await context.OrderDetails.Where(od => od.CostPrice == 0).ToListAsync();
        if (detailsToFix.Any())
        {
            foreach (var detail in detailsToFix)
            {
                // Use 40% of the unit price at time of sale as estimated cost
                detail.CostPrice = Math.Round(detail.UnitPrice * 0.4m, 0);
            }
            await context.SaveChangesAsync();
        }
    }

    /// <summary>
    /// Seeds 35 new diverse products across multiple categories.
    /// Only adds products that don't already exist (by name).
    /// </summary>
    private static async Task SeedNewProductsAsync(ApplicationDbContext context)
    {
        var cats = await context.Categories.ToListAsync();

        // Helper to get category ID by name
        int CatId(string name) => cats.First(c => c.Name == name).Id;

        // Define 35 new products with their category, prices, stock, and images
        var newProducts = new List<(string Name, decimal Price, decimal CostPrice, int Stock, string Category, string Image)>
        {
            // ═══════════════════════════════════════════════
            // BÁNH NGỌT (thêm 3 sản phẩm mới)
            // ═══════════════════════════════════════════════
            ("Bánh Mì Sandwich", 20000, 8000, 50, "Bánh Ngọt", "/uploads/products/banh_mi_sandwich.png"),
            ("Bánh Bông Lan", 35000, 14000, 40, "Bánh Ngọt", "/uploads/products/banh_bong_lan.png"),
            ("Bánh Quy Bơ (Hộp)", 65000, 30000, 25, "Bánh Ngọt", "/uploads/products/banh_quy_bo.png"),

            // ═══════════════════════════════════════════════
            // DẦU ĂN & GIA VỊ (5 sản phẩm)
            // ═══════════════════════════════════════════════
            ("Dầu Ăn (1 lít)", 42000, 32000, 60, "Dầu Ăn & Gia Vị", "/uploads/products/dau_an.png"),
            ("Nước Mắm (500ml)", 28000, 18000, 80, "Dầu Ăn & Gia Vị", "/uploads/products/nuoc_mam.png"),
            ("Nước Tương (500ml)", 18000, 10000, 70, "Dầu Ăn & Gia Vị", "/uploads/products/nuoc_tuong.png"),
            ("Bột Nêm (200g)", 22000, 12000, 90, "Dầu Ăn & Gia Vị", "/uploads/products/bot_ngot.png"),
            ("Đường Trắng (1kg)", 25000, 18000, 100, "Dầu Ăn & Gia Vị", "/uploads/products/duong_trang.png"),
            ("Muối Ăn (500g)", 8000, 4000, 120, "Dầu Ăn & Gia Vị", "/uploads/products/muoi_an.jpg"),
            ("Ớt Tươi (100g)", 5000, 2000, 150, "Dầu Ăn & Gia Vị", "/uploads/products/ot_tuoi.jpg"),

            // ═══════════════════════════════════════════════
            // MÌ & THỰC PHẨM KHÔ (5 sản phẩm)
            // ═══════════════════════════════════════════════
            ("Mì Gói (Gói)", 5000, 3000, 200, "Mì & Thực Phẩm Khô", "/uploads/products/mi_goi.png"),
            ("Gạo ST25 (5kg)", 120000, 90000, 30, "Mì & Thực Phẩm Khô", "/uploads/products/gao_st25.png"),
            ("Bún Khô (500g)", 18000, 10000, 80, "Mì & Thực Phẩm Khô", "/uploads/products/bun_kho.png"),
            ("Phở Khô (500g)", 22000, 12000, 70, "Mì & Thực Phẩm Khô", "/uploads/products/pho_kho.png"),
            ("Miến Dong (200g)", 15000, 8000, 60, "Mì & Thực Phẩm Khô", "/uploads/products/mien_dong.png"),

            // ═══════════════════════════════════════════════
            // SỮA & ĐỒ UỐNG (5 sản phẩm)
            // ═══════════════════════════════════════════════
            ("Sữa Tươi (1 lít)", 35000, 26000, 50, "Sữa & Đồ Uống", "/uploads/products/sua_tuoi.png"),
            ("Sữa Đặc (380g)", 20000, 14000, 80, "Sữa & Đồ Uống", "/uploads/products/sua_dac.png"),
            ("Nước Ngọt Lon (330ml)", 12000, 7000, 120, "Sữa & Đồ Uống", "/uploads/products/nuoc_ngot.jpg"),
            ("Nước Suối (500ml)", 6000, 3000, 200, "Sữa & Đồ Uống", "/uploads/products/nuoc_suoi.jpg"),
            ("Bia Lon (330ml)", 15000, 10000, 100, "Sữa & Đồ Uống", "/uploads/products/bia_lon.jpg"),
            ("Trà Túi Lọc (Hộp 25 gói)", 32000, 20000, 40, "Sữa & Đồ Uống", "/uploads/products/tra_lipton.jpg"),
            ("Cà Phê Hòa Tan (Hộp 20 gói)", 55000, 35000, 35, "Sữa & Đồ Uống", "/uploads/products/ca_phe_hoa_tan.jpg"),

            // ═══════════════════════════════════════════════
            // ĐỒ GIA DỤNG (3 sản phẩm)
            // ═══════════════════════════════════════════════
            ("Giấy Vệ Sinh (12 cuộn)", 55000, 38000, 40, "Đồ Gia Dụng", "/uploads/products/giay_ve_sinh.jpg"),
            ("Khăn Giấy (Gói 100 tờ)", 12000, 6000, 100, "Đồ Gia Dụng", "/uploads/products/khan_giay.jpg"),
            ("Nước Rửa Chén (750ml)", 28000, 16000, 60, "Đồ Gia Dụng", "/uploads/products/nuoc_rua_chen.jpg"),

            // ═══════════════════════════════════════════════
            // ĐỒ DÙNG CÁ NHÂN (5 sản phẩm)
            // ═══════════════════════════════════════════════
            ("Xà Phòng (Cục)", 8000, 4000, 150, "Đồ Dùng Cá Nhân", "/uploads/products/xa_phong.jpg"),
            ("Bàn Chải Đánh Răng", 15000, 6000, 100, "Đồ Dùng Cá Nhân", "/uploads/products/ban_chai_danh_rang.jpg"),
            ("Kem Đánh Răng (200g)", 32000, 18000, 70, "Đồ Dùng Cá Nhân", "/uploads/products/kem_danh_rang.jpg"),
            ("Sữa Tắm (500ml)", 65000, 38000, 40, "Đồ Dùng Cá Nhân", "/uploads/products/sua_tam.jpg"),
            ("Dầu Gội (400ml)", 58000, 34000, 45, "Đồ Dùng Cá Nhân", "/uploads/products/dau_goi.jpg"),

            // ═══════════════════════════════════════════════
            // SNACK & HẠT (3 sản phẩm)
            // ═══════════════════════════════════════════════
            ("Snack Khoai Tây (Bịch)", 18000, 10000, 80, "Snack & Hạt", "/uploads/products/snack_khoai_tay.jpg"),
            ("Hạt Hướng Dương (200g)", 25000, 14000, 60, "Snack & Hạt", "/uploads/products/hat_huong_duong.jpg"),
            ("Bánh Tráng Trộn", 15000, 7000, 70, "Snack & Hạt", "/uploads/products/banh_trang_tron.png"),
            ("Kẹo Dừa Bến Tre (200g)", 22000, 10000, 50, "Snack & Hạt", "/uploads/products/keo_dua.png"),

            // ═══════════════════════════════════════════════
            // THỰC PHẨM TƯƠI (2 sản phẩm)
            // ═══════════════════════════════════════════════
            ("Trứng Gà (Vỉ 10 quả)", 35000, 25000, 50, "Thực Phẩm Tươi", "/uploads/products/trung_ga.jpg"),
        };

        var existingNames = await context.Products.Select(p => p.Name).ToListAsync();
        var productsToAdd = new List<Product>();

        foreach (var (name, price, costPrice, stock, category, image) in newProducts)
        {
            if (!existingNames.Contains(name))
            {
                productsToAdd.Add(new Product
                {
                    Name = name,
                    Price = price,
                    CostPrice = costPrice,
                    StockQuantity = stock,
                    CategoryId = CatId(category),
                    ImageUrl = image
                });
            }
        }

        if (productsToAdd.Any())
        {
            context.Products.AddRange(productsToAdd);
            await context.SaveChangesAsync();
        }
    }
}
