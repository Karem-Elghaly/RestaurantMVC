using Microsoft.EntityFrameworkCore;                  // عشان IEntityTypeConfiguration وDeleteBehavior
using Microsoft.EntityFrameworkCore.Metadata.Builders; // عشان EntityTypeBuilder
using Restaurant.Domain.Entities;                     // عشان Cart

namespace Restaurant.Infrastructure.Data.Configurations; // مساحة اسم الـ Configurations

public class CartConfiguration : IEntityTypeConfiguration<Cart> // إعدادات جدول Carts
{
    public void Configure(EntityTypeBuilder<Cart> builder)
    {
        builder.Property(c => c.UserId).IsRequired().HasMaxLength(450); // 450 هو طول مفتاح المستخدم في Identity

        builder.Ignore(c => c.Total); // Total خاصية محسوبة، منعمللهاش عمود في الداتابيز

        // مفيش Foreign Key على UserId هنا لأن UserId ممكن يكون معرف جلسة ضيف مش موجود في جدول المستخدمين

        builder.HasIndex(c => c.UserId)  // Index على المستخدم
               .IsUnique()               // كل مستخدم أو ضيف ليه سلة واحدة بس
               .HasFilter("[IsDeleted] = 0"); // على غير المحذوف

        builder.HasMany(c => c.Items)        // السلة فيها عناصر كتير
               .WithOne(i => i.Cart)         // والعنصر تابع لسلة واحدة
               .HasForeignKey(i => i.CartId) // المفتاح الأجنبي
               .OnDelete(DeleteBehavior.Cascade); // لو السلة اتحذفت العناصر تتحذف معاها
    }
}