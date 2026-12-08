using Microsoft.EntityFrameworkCore;                  // عشان IEntityTypeConfiguration وDeleteBehavior
using Microsoft.EntityFrameworkCore.Metadata.Builders; // عشان EntityTypeBuilder
using Restaurant.Domain.Entities;                     // عشان OrderItem

namespace Restaurant.Infrastructure.Data.Configurations; // مساحة اسم الـ Configurations

public class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem> // إعدادات جدول OrderItems
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.Property(i => i.ItemName).IsRequired().HasMaxLength(150); // اسم الصنف وقت الطلب
        builder.Property(i => i.UnitPrice).HasPrecision(18, 2);           // دقة السعر

        builder.Ignore(i => i.LineTotal); // خاصية محسوبة، منعمللهاش عمود

        builder.ToTable(t => t.HasCheckConstraint("CK_OrderItems_Quantity", "[Quantity] > 0")); // الكمية أكبر من صفر

        builder.HasOne(i => i.Order)           // السطر تابع لطلب
               .WithMany(o => o.Items)         // والطلب فيه سطور كتير
               .HasForeignKey(i => i.OrderId)  // المفتاح الأجنبي
               .OnDelete(DeleteBehavior.Cascade); // لو الطلب اتحذف السطور تتحذف معاه

        builder.HasOne(i => i.MenuItem)          // السطر مرتبط بصنف
               .WithMany()                       // من غير Navigation راجعة
               .HasForeignKey(i => i.MenuItemId) // المفتاح الأجنبي
               .OnDelete(DeleteBehavior.Restrict); // يمنع حذف صنف موجود في طلبات قديمة
    }
}