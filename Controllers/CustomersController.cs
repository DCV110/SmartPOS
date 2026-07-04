using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartPOS.Models;
using SmartPOS.Repositories;

namespace SmartPOS.Controllers;

[Authorize(Roles = "Admin")]
public class CustomersController : Controller
{
    private readonly IUnitOfWork _unitOfWork;

    public CustomersController(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IActionResult> Index()
    {
        var customers = await _unitOfWork.Customers.GetAllAsync();

        // Load order count and total spent for each customer
        var allOrders = await _unitOfWork.Orders.GetAllAsync();
        var customerStats = new Dictionary<int, (int OrderCount, decimal TotalSpent)>();

        foreach (var customer in customers)
        {
            var customerOrders = allOrders.Where(o => o.CustomerId == customer.Id && o.Status == "Completed");
            customerStats[customer.Id] = (customerOrders.Count(), customerOrders.Sum(o => o.TotalAmount));
        }

        ViewBag.CustomerStats = customerStats;
        return View(customers);
    }

    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Id,Name,Phone,Address")] Customer customer)
    {
        if (ModelState.IsValid)
        {
            await _unitOfWork.Customers.AddAsync(customer);
            await _unitOfWork.SaveAsync();
            return RedirectToAction(nameof(Index));
        }
        return View(customer);
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var customer = await _unitOfWork.Customers.GetByIdAsync(id.Value);
        if (customer == null) return NotFound();

        return View(customer);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Phone,Address")] Customer customer)
    {
        if (id != customer.Id) return NotFound();

        if (ModelState.IsValid)
        {
            _unitOfWork.Customers.Update(customer);
            await _unitOfWork.SaveAsync();
            return RedirectToAction(nameof(Index));
        }
        return View(customer);
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var customer = await _unitOfWork.Customers.GetByIdAsync(id.Value);
        if (customer == null) return NotFound();

        // Check FK references
        var orders = await _unitOfWork.Orders.FindAsync(o => o.CustomerId == id.Value);
        ViewBag.OrderCount = orders.Count();

        return View(customer);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var customer = await _unitOfWork.Customers.GetByIdAsync(id);
        if (customer != null)
        {
            // Check if customer has orders
            var orders = await _unitOfWork.Orders.FindAsync(o => o.CustomerId == id);
            if (orders.Any())
            {
                TempData["Error"] = $"Không thể xóa khách hàng \"{customer.Name}\" vì đã có {orders.Count()} đơn hàng liên quan!";
                return RedirectToAction(nameof(Index));
            }

            _unitOfWork.Customers.Remove(customer);
            await _unitOfWork.SaveAsync();
            TempData["Success"] = $"Đã xóa khách hàng \"{customer.Name}\" thành công.";
        }
        return RedirectToAction(nameof(Index));
    }

    // ---- Customer Purchase History ----
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var customer = await _unitOfWork.Customers.GetByIdAsync(id.Value);
        if (customer == null) return NotFound();

        // Load all orders for this customer
        var allOrders = await _unitOfWork.Orders.GetAllAsync();
        var customerOrders = allOrders
            .Where(o => o.CustomerId == customer.Id)
            .OrderByDescending(o => o.OrderDate)
            .ToList();

        // Calculate stats
        var completedOrders = customerOrders.Where(o => o.Status == "Completed").ToList();
        ViewBag.TotalSpent = completedOrders.Sum(o => o.TotalAmount);
        ViewBag.OrderCount = customerOrders.Count;
        ViewBag.CompletedCount = completedOrders.Count;
        ViewBag.AvgOrderValue = completedOrders.Any() ? completedOrders.Average(o => o.TotalAmount) : 0;
        ViewBag.TotalPointsEarned = completedOrders.Sum(o => o.PointsEarned);
        ViewBag.TotalPointsUsed = completedOrders.Sum(o => o.PointsUsed);
        ViewBag.Orders = customerOrders;

        return View(customer);
    }
}
