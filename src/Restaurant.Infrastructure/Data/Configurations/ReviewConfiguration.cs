using Microsoft.EntityFrameworkCore;                  // عشان IEntityTypeConfiguration وDeleteBehavior
using Microsoft.EntityFrameworkCore.Metadata.Builders; // عشان EntityTypeBuilder
using Restaurant.Domain.Entities;                     // عشان Review
using Restaurant.Infrastructure.Identity;             // عشان ApplicationUser

namespace Restaurant.Infrastructure.Data.Configurations; // مساحة اسم الـ Configurations

public class ReviewConfiguration : IEntityTypeConfiguration<Review> // إعدادات جدول Reviews
{
    public void Configure(EntityTypeBuilder<Review> builder)
    {
        builder.Property(r => r.UserId).IsRequired().HasMaxLength(450);     // صاحب التقييم
        builder.Property(r => r.UserName).IsRequired().HasMaxLength(100);   // اسمه
        builder.Property(r => r.Comment).HasMaxLength(1000);                // التعليق

        builder.ToTable(t => t.HasCheckConstraint("CK_Reviews_Rating", "[Rating] >= 1 AND [Rating] <= 5")); // النجوم من 1 لـ 5

        builder.HasOne(r => r.MenuItem)          // التقييم لصنف واحد
               .WithMany(m => m.Reviews)         // والصنف عنده تقييمات كتير
               .HasForeignKey(r => r.MenuItemId) // المفتاح الأجنبي
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()        // التقييم من مستخدم
               .WithMany()
               .HasForeignKey(r => r.UserId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(r => new { r.UserId, r.MenuItemId }) // Index مركب
               .IsUnique()                                    // المستخدم يقيّم الصنف مرة واحدة بس
               .HasFilter("[IsDeleted] = 0");
    }
}