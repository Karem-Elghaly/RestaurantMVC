using Microsoft.EntityFrameworkCore;                  // عشان IEntityTypeConfiguration وDeleteBehavior
using Microsoft.EntityFrameworkCore.Metadata.Builders; // عشان EntityTypeBuilder
using Restaurant.Domain.Entities;                     // عشان Favorite
using Restaurant.Infrastructure.Identity;             // عشان ApplicationUser

namespace Restaurant.Infrastructure.Data.Configurations; // مساحة اسم الـ Configurations

public class FavoriteConfiguration : IEntityTypeConfiguration<Favorite> // إعدادات جدول Favorites
{
    public void Configure(EntityTypeBuilder<Favorite> builder)
    {
        builder.Property(f => f.UserId).IsRequired().HasMaxLength(450); // المستخدم

        builder.HasOne(f => f.MenuItem)          // المفضلة لصنف واحد
               .WithMany(m => m.Favorites)       // والصنف ممكن يبقى مفضل عند ناس كتير
               .HasForeignKey(f => f.MenuItemId) // المفتاح الأجنبي
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()        // المفضلة بتاعة مستخدم
               .WithMany()
               .HasForeignKey(f => f.UserId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(f => new { f.UserId, f.MenuItemId }) // Index مركب
               .IsUnique()                                    // نفس الصنف مينفعش يتضاف مرتين لنفس المستخدم
               .HasFilter("[IsDeleted] = 0");
    }
}