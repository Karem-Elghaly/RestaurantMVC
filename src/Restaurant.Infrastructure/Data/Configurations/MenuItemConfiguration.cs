using Microsoft.EntityFrameworkCore;                  // عشان IEntityTypeConfiguration وDeleteBehavior
using Microsoft.EntityFrameworkCore.Metadata.Builders; // عشان EntityTypeBuilder
using Restaurant.Domain.Entities;                     // عشان MenuItem

namespace Restaurant.Infrastructure.Data.Configurations; // مساحة اسم الـ Configurations

public class MenuItemConfiguration : IEntityTypeConfiguration<MenuItem> // إعدادات جدول MenuItems
{
    public void Configure(EntityTypeBuilder<MenuItem> builder)
    {
        builder.Property(m => m.Name).IsRequired().HasMaxLength(150);          // الاسم مطلوب وأقصى 150
        builder.Property(m => m.Description).IsRequired().HasMaxLength(1000);  // الوصف مطلوب وأقصى 1000
        builder.Property(m => m.Ingredients).HasMaxLength(500);                // المكونات أقصى 500
        builder.Property(m => m.ImageUrl).HasMaxLength(300);                   // مسار الصورة أقصى 300
        builder.Property(m => m.Price).HasPrecision(18, 2);                    // السعر: 18 رقم إجمالي منهم 2 بعد العلامة العشرية

        builder.ToTable(t => t.HasCheckConstraint("CK_MenuItems_Price", "[Price] > 0")); // قيد في الداتابيز: السعر لازم يكون أكبر من صفر

        builder.HasOne(m => m.Category)          // الصنف ليه تصنيف واحد
               .WithMany(c => c.MenuItems)       // والتصنيف عنده أصناف كتير
               .HasForeignKey(m => m.CategoryId) // المفتاح الأجنبي
               .OnDelete(DeleteBehavior.Restrict); // يمنع حذف تصنيف لسه فيه أصناف

        builder.HasIndex(m => m.CategoryId);   // Index لتسريع الفلترة بالتصنيف
        builder.HasIndex(m => m.Name);         // Index لتسريع البحث بالاسم
    }
}