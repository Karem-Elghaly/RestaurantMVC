using Microsoft.EntityFrameworkCore;                  // عشان IEntityTypeConfiguration وDeleteBehavior
using Microsoft.EntityFrameworkCore.Metadata.Builders; // عشان EntityTypeBuilder
using Restaurant.Domain.Entities;                     // عشان Order
using Restaurant.Infrastructure.Identity;             // عشان ApplicationUser

namespace Restaurant.Infrastructure.Data.Configurations; // مساحة اسم الـ Configurations

public class OrderConfiguration : IEntityTypeConfiguration<Order> // إعدادات جدول Orders
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.Property(o => o.OrderNumber).IsRequired().HasMaxLength(30);       // رقم الطلب مطلوب وأقصى 30
        builder.Property(o => o.UserId).IsRequired().HasMaxLength(450);           // صاحب الطلب
        builder.Property(o => o.DeliveryAddress).IsRequired().HasMaxLength(300);  // العنوان مطلوب
        builder.Property(o => o.PhoneNumber).IsRequired().HasMaxLength(20);       // الموبايل مطلوب
        builder.Property(o => o.Notes).HasMaxLength(500);                         // الملاحظات اختيارية
        builder.Property(o => o.StripeSessionId).HasMaxLength(200);               // معرف جلسة Stripe

        builder.Property(o => o.SubTotal).HasPrecision(18, 2);        // دقة المبالغ
        builder.Property(o => o.DiscountAmount).HasPrecision(18, 2);  // دقة الخصم
        builder.Property(o => o.Total).HasPrecision(18, 2);           // دقة الإجمالي

        builder.HasOne<ApplicationUser>()        // الطلب مرتبط بمستخدم (من غير Navigation Property في الـ Domain)
               .WithMany()                       // المستخدم عنده طلبات كتير
               .HasForeignKey(o => o.UserId)     // المفتاح الأجنبي
               .OnDelete(DeleteBehavior.Restrict); // يمنع حذف مستخدم عنده طلبات

        builder.HasOne(o => o.PromoCode)               // الطلب ممكن يكون ليه كود خصم
               .WithMany()                             // الكود ممكن يتستخدم في طلبات كتير
               .HasForeignKey(o => o.PromoCodeId)      // المفتاح الأجنبي (nullable)
               .OnDelete(DeleteBehavior.Restrict);     // يمنع حذف كود مستخدم

        builder.HasIndex(o => o.OrderNumber).IsUnique().HasFilter("[IsDeleted] = 0"); // رقم الطلب فريد
        builder.HasIndex(o => o.UserId);          // لتسريع جلب طلبات عميل
        builder.HasIndex(o => o.Status);          // لتسريع الفلترة بالحالة في لوحة الأدمن
        builder.HasIndex(o => o.CreatedAt);       // لتسريع إحصائيات المبيعات بالتاريخ
        builder.HasIndex(o => o.StripeSessionId); // لتسريع البحث بالجلسة وقت الـ Webhook
    }
}