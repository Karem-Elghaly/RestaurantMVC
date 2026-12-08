using Microsoft.EntityFrameworkCore;                  // عشان IEntityTypeConfiguration
using Microsoft.EntityFrameworkCore.Metadata.Builders; // عشان EntityTypeBuilder
using Restaurant.Domain.Entities;                     // عشان Category

namespace Restaurant.Infrastructure.Data.Configurations; // مساحة اسم الـ Configurations

public class CategoryConfiguration : IEntityTypeConfiguration<Category> // إعدادات جدول Categories
{
    public void Configure(EntityTypeBuilder<Category> builder) // الـ builder بنظبط بيه الجدول
    {
        builder.Property(c => c.Name).IsRequired().HasMaxLength(100);   // الاسم مطلوب وأقصى طول 100 حرف
        builder.Property(c => c.Description).HasMaxLength(500);         // الوصف أقصى طول 500
        builder.Property(c => c.ImageUrl).HasMaxLength(300);            // مسار الصورة أقصى طول 300

        builder.HasIndex(c => c.Name)    // Index على الاسم
               .IsUnique()               // مينفعش اسمين تصنيف يتكرروا
               .HasFilter("[IsDeleted] = 0"); // الشرط بيتطبق على غير المحذوف بس، عشان نقدر نعيد استخدام اسم تصنيف اتحذف
    }
}