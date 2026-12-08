using Microsoft.EntityFrameworkCore.Storage;            // عشان IDbContextTransaction
using Restaurant.Application.Interfaces.Repositories;   // عشان IUnitOfWork وIGenericRepository
using Restaurant.Domain.Entities;                       // عشان الـ Entities
using Restaurant.Infrastructure.Data;                   // عشان AppDbContext

namespace Restaurant.Infrastructure.Repositories; // مساحة اسم الـ Repositories

public class UnitOfWork : IUnitOfWork // بينفذ عقد الـ Unit of Work
{
    private readonly AppDbContext _context;     // الـ Context المشترك بين كل الـ Repositories
    private IDbContextTransaction? _transaction; // الـ Transaction الحالية (null لو مفيش واحدة شغالة)

    // كل Repository متخزن في متغير، وبيتعمل أول مرة بس نطلبه (Lazy Initialization)
    private IGenericRepository<Category>? _categories;
    private IGenericRepository<MenuItem>? _menuItems;
    private IGenericRepository<Cart>? _carts;
    private IGenericRepository<CartItem>? _cartItems;
    private IGenericRepository<Order>? _orders;
    private IGenericRepository<OrderItem>? _orderItems;
    private IGenericRepository<PromoCode>? _promoCodes;
    private IGenericRepository<Table>? _tables;
    private IGenericRepository<Reservation>? _reservations;
    private IGenericRepository<Review>? _reviews;
    private IGenericRepository<Favorite>? _favorites;

    public UnitOfWork(AppDbContext context) => _context = context; // الـ Context بييجي من الـ DI

    // ??= معناها: لو المتغير null اعمل Repository جديد وخزنه، ولو موجود رجّعه زي ما هو
    public IGenericRepository<Category> Categories => _categories ??= new GenericRepository<Category>(_context);
    public IGenericRepository<MenuItem> MenuItems => _menuItems ??= new GenericRepository<MenuItem>(_context);
    public IGenericRepository<Cart> Carts => _carts ??= new GenericRepository<Cart>(_context);
    public IGenericRepository<CartItem> CartItems => _cartItems ??= new GenericRepository<CartItem>(_context);
    public IGenericRepository<Order> Orders => _orders ??= new GenericRepository<Order>(_context);
    public IGenericRepository<OrderItem> OrderItems => _orderItems ??= new GenericRepository<OrderItem>(_context);
    public IGenericRepository<PromoCode> PromoCodes => _promoCodes ??= new GenericRepository<PromoCode>(_context);
    public IGenericRepository<Table> Tables => _tables ??= new GenericRepository<Table>(_context);
    public IGenericRepository<Reservation> Reservations => _reservations ??= new GenericRepository<Reservation>(_context);
    public IGenericRepository<Review> Reviews => _reviews ??= new GenericRepository<Review>(_context);
    public IGenericRepository<Favorite> Favorites => _favorites ??= new GenericRepository<Favorite>(_context);

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => await _context.SaveChangesAsync(cancellationToken); // احفظ كل التغييرات المتراكمة مرة واحدة

    public async Task BeginTransactionAsync()
        => _transaction = await _context.Database.BeginTransactionAsync(); // ابدأ Transaction وخزنها

    public async Task CommitAsync()
    {
        if (_transaction is null) return;         // لو مفيش Transaction مفيش حاجة نأكدها
        await _transaction.CommitAsync();         // أكّد الـ Transaction
        await _transaction.DisposeAsync();        // أقفلها وحرر مواردها
        _transaction = null;                      // صفّر المتغير
    }

    public async Task RollbackAsync()
    {
        if (_transaction is null) return;         // لو مفيش Transaction مفيش حاجة نلغيها
        await _transaction.RollbackAsync();       // ألغي كل اللي حصل جواها
        await _transaction.DisposeAsync();        // أقفلها
        _transaction = null;                      // صفّر المتغير
    }

    public void Dispose()
    {
        _transaction?.Dispose(); // أقفل الـ Transaction لو لسه مفتوحة
        _context.Dispose();      // أقفل الاتصال بالداتابيز
    }
}