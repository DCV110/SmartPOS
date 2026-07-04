using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SmartPOS.Models;
using SmartPOS.Repositories;
using SmartPOS.Services;

namespace SmartPOS.Controllers;

[Authorize(Roles = "Admin,Staff")]
public class POSController : Controller
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IActivityLogService _activityLog;

    public POSController(IUnitOfWork unitOfWork, UserManager<ApplicationUser> userManager, IActivityLogService activityLog)
    {
        _unitOfWork = unitOfWork;
        _userManager = userManager;
        _activityLog = activityLog;
    }

    public async Task<IActionResult> Index()
    {
        var products = await _unitOfWork.Products.GetAllAsync();
        var categories = await _unitOfWork.Categories.GetAllAsync();

        ViewBag.Categories = categories;

        return View(products.Where(p => p.StockQuantity > 0));
    }

    // ---- Lookup customer by phone number ----
    [HttpGet]
    public async Task<IActionResult> LookupCustomer(string phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
            return Json(new { found = false });

        // Normalize phone: remove spaces, dashes
        phone = phone.Trim().Replace(" ", "").Replace("-", "");

        var customers = await _unitOfWork.Customers.FindAsync(c => c.Phone == phone);
        var customer = customers.FirstOrDefault();

        if (customer != null)
        {
            return Json(new
            {
                found = true,
                id = customer.Id,
                name = customer.Name,
                phone = customer.Phone,
                loyaltyPoints = customer.LoyaltyPoints,
                // 10 points = 1,000 VND discount (1 point = 100 VND)
                maxDiscount = customer.LoyaltyPoints * 100
            });
        }

        return Json(new { found = false, phone });
    }

    [HttpPost]
    public async Task<IActionResult> Checkout([FromBody] CheckoutRequest request)
    {
        if (request == null || !request.Items.Any())
        {
            return BadRequest("Giỏ hàng trống");
        }

        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId)) return Unauthorized();

        // ---- Resolve Customer (by ID or phone) ----
        Customer? customer = null;

        if (request.CustomerId.HasValue && request.CustomerId.Value > 0)
        {
            customer = await _unitOfWork.Customers.GetByIdAsync(request.CustomerId.Value);
        }
        else if (!string.IsNullOrWhiteSpace(request.CustomerPhone))
        {
            // Lookup by phone — auto-create loyal customer if not found
            var phone = request.CustomerPhone.Trim().Replace(" ", "").Replace("-", "");
            var matches = await _unitOfWork.Customers.FindAsync(c => c.Phone == phone);
            customer = matches.FirstOrDefault();

            if (customer == null && !string.IsNullOrWhiteSpace(request.CustomerName))
            {
                // Create new loyal customer
                customer = new Customer
                {
                    Name = request.CustomerName.Trim(),
                    Phone = phone,
                    LoyaltyPoints = 0
                };
                await _unitOfWork.Customers.AddAsync(customer);
                await _unitOfWork.SaveAsync();
            }
        }

        // ---- Calculate order total ----
        var order = new Order
        {
            OrderDate = DateTime.Now,
            UserId = userId,
            CustomerId = customer?.Id,
            Status = "Completed",
            PaymentMethod = request.PaymentMethod ?? "Cash",
            TotalAmount = 0
        };

        decimal subtotal = 0;

        foreach (var item in request.Items)
        {
            var product = await _unitOfWork.Products.GetByIdAsync(item.ProductId);
            if (product != null)
            {
                if (product.StockQuantity < item.Quantity)
                {
                    return BadRequest($"Không đủ hàng cho {product.Name}");
                }

                product.StockQuantity -= item.Quantity;
                _unitOfWork.Products.Update(product);

                var orderDetail = new OrderDetail
                {
                    ProductId = product.Id,
                    Quantity = item.Quantity,
                    UnitPrice = product.Price,
                    CostPrice = product.CostPrice
                };

                order.OrderDetails.Add(orderDetail);
                subtotal += (product.Price * item.Quantity);
            }
        }

        // ---- Apply loyalty points discount ----
        decimal discountAmount = 0;
        decimal pointsUsed = 0;

        if (customer != null && request.PointsToRedeem > 0)
        {
            // Validate: can't use more points than customer has
            pointsUsed = Math.Min(request.PointsToRedeem, customer.LoyaltyPoints);
            // 10 points = 1,000 VND discount (1 point = 100 VND)
            discountAmount = pointsUsed * 100;
            // Can't discount more than subtotal
            if (discountAmount > subtotal)
            {
                discountAmount = subtotal;
                pointsUsed = Math.Ceiling(discountAmount / 100);
            }

            // Deduct points
            customer.LoyaltyPoints -= pointsUsed;
        }

        // Final total after discount
        var promoDiscount = 0m;
        if (request.PromotionId.HasValue && request.PromotionId.Value > 0)
        {
            var promo = await _unitOfWork.Promotions.GetByIdAsync(request.PromotionId.Value);
            if (promo != null && promo.IsActive && promo.StartDate <= DateTime.Now && promo.EndDate >= DateTime.Now)
            {
                if (subtotal >= promo.MinOrderAmount)
                {
                    if (promo.DiscountType == "Percentage")
                    {
                        promoDiscount = subtotal * promo.DiscountValue / 100m;
                        if (promo.MaxDiscountAmount > 0 && promoDiscount > promo.MaxDiscountAmount)
                            promoDiscount = promo.MaxDiscountAmount;
                    }
                    else
                    {
                        promoDiscount = promo.DiscountValue;
                    }
                    promoDiscount = Math.Min(promoDiscount, subtotal - discountAmount);
                }
            }
        }

        order.TotalAmount = subtotal - discountAmount - promoDiscount;
        order.DiscountAmount = discountAmount + promoDiscount;
        order.PointsUsed = pointsUsed;

        // ---- Earn new points: 10,000đ = 1 point ----
        // Example: 50,000đ ÷ 10,000 = 5 points
        decimal pointsEarned = Math.Floor(order.TotalAmount / 10000m);
        order.PointsEarned = pointsEarned;

        if (customer != null)
        {
            customer.LoyaltyPoints += pointsEarned;
            _unitOfWork.Customers.Update(customer);
        }

        // ---- Record amount received (for cash change) ----
        order.AmountReceived = request.AmountReceived > 0 ? request.AmountReceived : order.TotalAmount;
        decimal changeAmount = Math.Max(0, order.AmountReceived - order.TotalAmount);

        await _unitOfWork.Orders.AddAsync(order);
        await _unitOfWork.SaveAsync();

        // Audit log
        await _activityLog.LogAsync(userId, "CreateOrder",
            $"Tạo đơn hàng #{order.Id} — {order.TotalAmount:N0}₫ ({order.PaymentMethod})",
            "Order", order.Id);

        return Ok(new
        {
            orderId = order.Id,
            message = "Thanh toán thành công",
            subtotal,
            discount = discountAmount,
            total = order.TotalAmount,
            pointsEarned,
            pointsUsed,
            customerName = customer?.Name,
            customerPoints = customer?.LoyaltyPoints ?? 0,
            paymentMethod = order.PaymentMethod,
            amountReceived = order.AmountReceived,
            changeAmount
        });
    }

    // ---- AJAX Search API ----
    [HttpGet]
    public async Task<IActionResult> SearchProducts(string query)
    {
        var products = await _unitOfWork.Products.GetAllAsync();
        var filtered = products
            .Where(p => p.StockQuantity > 0 &&
                        (string.IsNullOrEmpty(query) || p.Name.Contains(query, StringComparison.OrdinalIgnoreCase)))
            .Select(p => new
            {
                p.Id,
                p.Name,
                p.Price,
                p.ImageUrl,
                p.StockQuantity,
                p.CategoryId
            })
            .Take(10)
            .ToList();

        return Json(filtered);
    }

    // ---- VietQR: Get bank settings for QR generation ----
    [HttpGet]
    public async Task<IActionResult> GetBankSettings()
    {
        var settingsList = await _unitOfWork.StoreSettings.GetAllAsync();
        var settings = settingsList.FirstOrDefault();

        if (settings == null || string.IsNullOrEmpty(settings.BankId) || string.IsNullOrEmpty(settings.BankAccountNumber))
        {
            return Json(new { configured = false });
        }

        return Json(new
        {
            configured = true,
            bankId = settings.BankId,
            accountNumber = settings.BankAccountNumber,
            accountName = settings.BankAccountName ?? ""
        });
    }

    // ---- Barcode Scanner: Lookup product by barcode ----
    [HttpGet]
    public async Task<IActionResult> GetProductByBarcode(string barcode)
    {
        if (string.IsNullOrWhiteSpace(barcode))
            return Json(new { found = false });

        barcode = barcode.Trim();
        var products = await _unitOfWork.Products.FindAsync(p => p.Barcode == barcode);
        var product = products.FirstOrDefault();

        if (product != null && product.StockQuantity > 0)
        {
            return Json(new
            {
                found = true,
                id = product.Id,
                name = product.Name,
                price = product.Price,
                imageUrl = product.ImageUrl,
                stockQuantity = product.StockQuantity,
                categoryId = product.CategoryId
            });
        }

        return Json(new { found = false, barcode });
    }
}

public class CheckoutRequest
{
    public int? CustomerId { get; set; }
    public string? CustomerPhone { get; set; }
    public string? CustomerName { get; set; }
    public decimal PointsToRedeem { get; set; } = 0;
    public string? PaymentMethod { get; set; } = "Cash";
    public decimal AmountReceived { get; set; } = 0;
    public int? PromotionId { get; set; }
    public List<CartItem> Items { get; set; } = new List<CartItem>();
}

public class CartItem
{
    public int ProductId { get; set; }
    public int Quantity { get; set; }
}
