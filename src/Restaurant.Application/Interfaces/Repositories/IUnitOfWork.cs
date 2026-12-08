using Restaurant.Domain.Entities; // عشان نشوف الـ Entities

namespace Restaurant.Application.Interfaces.Repositories; // مساحة اسم عقود الـ Repositories

// الـ Unit of Work: بيجمع كل الـ Repositories ويحفظ كل التغييرات مرة واحدة
public interface IUnitOfWork : IDisposable // IDisposable عشان نقفل الاتصال بالداتابيز بعد الاستخدام
{
    IGenericRepository<Category> Categories { get; }       // Repository التصنيفات
    IGenericRepository<MenuItem> MenuItems { get; }        // Repository الأصناف
    IGenericRepository<Cart> Carts { get; }                // Repository السلال
    IGenericRepository<CartItem> CartItems { get; }        // Repository عناصر السلة
    IGenericRepository<Order> Orders { get; }              // Repository الطلبات
    IGenericRepository<OrderItem> OrderItems { get; }      // Repository عناصر الطلبات
    IGenericRepository<PromoCode> PromoCodes { get; }      // Repository أكواد الخصم
    IGenericRepository<Table> Tables { get; }              // Repository الطاولات
    IGenericRepository<Reservation> Reservations { get; }  // Repository الحجوزات
    IGenericRepository<Review> Reviews { get; }            // Repository التقييمات
    IGenericRepository<Favorite> Favorites { get; }        // Repository المفضلة

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default); // احفظ كل التغييرات، وبيرجع عدد السجلات المتأثرة

    Task BeginTransactionAsync(); // ابدأ Transaction (مجموعة عمليات يا كلها تنجح يا كلها تفشل)

    Task CommitAsync(); // أكّد الـ Transaction واحفظ نهائياً

    Task RollbackAsync(); // ألغي الـ Transaction وارجع زي ما كان
}