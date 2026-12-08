using System.Linq.Expressions;                           // عشان نبني شرط الـ Soft Delete ديناميكياً
using Microsoft.AspNetCore.Identity.EntityFrameworkCore; // عشان IdentityDbContext
using Microsoft.EntityFrameworkCore;                     // عشان DbContext وDbSet
using Restaurant.Domain.Common;                          // عشان BaseEntity
using Restaurant.Domain.Entities;                        // عشان كل الـ Entities
using Restaurant.Infrastructure.Identity;                // عشان ApplicationUser وApplicationRole

namespace Restaurant.Infrastructure.Data; // مساحة اسم الداتا

// بنرث من IdentityDbContext عشان جداول المستخدمين والأدوار تتعمل مع جداولنا في نفس الداتابيز
// الـ string هو نوع مفتاح المستخدم والدور (GUID كنص)
public class AppDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, string>
{
    // الـ Constructor بياخد الإعدادات (Connection String ونوع الداتابيز) ويمررها للأب
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Category> Categories => Set<Category>();         // جدول التصنيفات
    public DbSet<MenuItem> MenuItems => Set<MenuItem>();          // جدول الأصناف
    public DbSet<Cart> Carts => Set<Cart>();                      // جدول السلال
    public DbSet<CartItem> CartItems => Set<CartItem>();          // جدول عناصر السلة
    public DbSet<Order> Orders => Set<Order>();                   // جدول الطلبات
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();       // جدول عناصر الطلبات
    public DbSet<PromoCode> PromoCodes => Set<PromoCode>();       // جدول أكواد الخصم
    public DbSet<Table> Tables => Set<Table>();                   // جدول الطاولات
    public DbSet<Reservation> Reservations => Set<Reservation>(); // جدول الحجوزات
    public DbSet<Review> Reviews => Set<Review>();                // جدول التقييمات
    public DbSet<Favorite> Favorites => Set<Favorite>();          // جدول المفضلة

    // بتتنفذ مرة واحدة وقت بناء الموديل، وهنا بنظبط الجداول والعلاقات
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder); // لازم نناديها الأول عشان Identity يبني جداوله

        // بتدور في المشروع على كل كلاس بينفذ IEntityTypeConfiguration وتطبقه أوتوماتيك
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // لف على كل الـ Entities المسجلة في الموديل
        foreach (var entityType in builder.Model.GetEntityTypes())
        {
            // نتأكد إن الـ Entity دي بترث من BaseEntity (يعني عندها IsDeleted)
            if (typeof(BaseEntity).IsAssignableFrom(entityType.ClrType))
            {
                var parameter = Expression.Parameter(entityType.ClrType, "e");              // الباراميتر e في e => ...
                var property = Expression.Property(parameter, nameof(BaseEntity.IsDeleted)); // e.IsDeleted
                var condition = Expression.Equal(property, Expression.Constant(false));     // e.IsDeleted == false
                var filter = Expression.Lambda(condition, parameter);                       // e => e.IsDeleted == false

                entityType.SetQueryFilter(filter); // Global Query Filter: أي استعلام هيستبعد المحذوف تلقائي
            }
        }
    }

    // بنعدّل SaveChangesAsync عشان نحدّث UpdatedAt أوتوماتيك
    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // لف على كل الـ Entities اللي بترث من BaseEntity وفيها تغييرات
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Modified) // لو السجل اتعدّل
            {
                entry.Entity.UpdatedAt = DateTime.UtcNow; // سجّل وقت التعديل
            }
        }

        return base.SaveChangesAsync(cancellationToken); // كمل الحفظ العادي
    }
}