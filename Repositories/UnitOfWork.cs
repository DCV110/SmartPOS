using SmartPOS.Data;
using SmartPOS.Models;

namespace SmartPOS.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _context;

    public IRepository<Category> Categories { get; private set; }
    public IRepository<Product> Products { get; private set; }
    public IRepository<Customer> Customers { get; private set; }
    public IRepository<Order> Orders { get; private set; }
    public IRepository<OrderDetail> OrderDetails { get; private set; }
    public IRepository<StockImport> StockImports { get; private set; }
    public IRepository<StoreSettings> StoreSettings { get; private set; }
    public IRepository<Supplier> Suppliers { get; private set; }
    public IRepository<ActivityLog> ActivityLogs { get; private set; }
    public IRepository<Promotion> Promotions { get; private set; }

    public UnitOfWork(ApplicationDbContext context)
    {
        _context = context;
        Categories = new Repository<Category>(_context);
        Products = new Repository<Product>(_context);
        Customers = new Repository<Customer>(_context);
        Orders = new Repository<Order>(_context);
        OrderDetails = new Repository<OrderDetail>(_context);
        StockImports = new Repository<StockImport>(_context);
        StoreSettings = new Repository<StoreSettings>(_context);
        Suppliers = new Repository<Supplier>(_context);
        ActivityLogs = new Repository<ActivityLog>(_context);
        Promotions = new Repository<Promotion>(_context);
    }

    public async Task<int> SaveAsync()
    {
        return await _context.SaveChangesAsync();
    }

    public void Dispose()
    {
        _context.Dispose();
    }
}
