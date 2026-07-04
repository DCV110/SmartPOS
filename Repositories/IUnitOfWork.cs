using SmartPOS.Data;
using SmartPOS.Models;

namespace SmartPOS.Repositories;

public interface IUnitOfWork : IDisposable
{
    IRepository<Category> Categories { get; }
    IRepository<Product> Products { get; }
    IRepository<Customer> Customers { get; }
    IRepository<Order> Orders { get; }
    IRepository<OrderDetail> OrderDetails { get; }
    IRepository<StockImport> StockImports { get; }
    IRepository<StoreSettings> StoreSettings { get; }
    IRepository<Supplier> Suppliers { get; }
    IRepository<ActivityLog> ActivityLogs { get; }
    IRepository<Promotion> Promotions { get; }
    Task<int> SaveAsync();
}
