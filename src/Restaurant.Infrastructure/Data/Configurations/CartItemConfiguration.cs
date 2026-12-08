using Microsoft.EntityFrameworkCore;                  // عشان IEntityTypeConfiguration وDeleteBehavior
using Microsoft.EntityFrameworkCore.Metadata.Builders; // عشان EntityTypeBuilder
using Restaurant.Domain.Entities;                     // عشان CartItem

namespace Restaurant.Infrastructure.Data.Configurations; // مساحة اسم الـ Configurations

public class CartItemConfiguration : IEntityTypeConfiguration<CartItem> // إعدادات جدول CartItems
{
    public void Configure(EntityTypeBuilder<CartItem> builder)
    {
        builder.ToTable(t => t.HasCheckConstraint("CK_CartItems_Quantity", "[Quantity] > 0")); // الكمية لازم أكبر من صفر

        builder.HasOne(i => i.MenuItem)          // العنصر مرتبط بصنف واحد
               .WithMany()                       // من غير Navigation راجعة في MenuItem
               .HasForeignKey(i => i.MenuItemId) // المفتاح الأجنبي
               .OnDelete(DeleteBehavior.Restrict); // يمنع الحذف الفعلي لصنف موجود في سلة

        builder.HasIndex(i => new { i.CartId, i.MenuItemId }) // Index مركب على السلة والصنف
               .IsUnique()                                    // نفس الصنف مينفعش يتكرر كسطرين في نفس السلة (بنزود الكمية بدل كده)
               .HasFilter("[IsDeleted] = 0");                 // على غير المحذوف
    }
}