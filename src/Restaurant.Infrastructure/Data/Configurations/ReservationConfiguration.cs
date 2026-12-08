using Microsoft.EntityFrameworkCore;                  // عشان IEntityTypeConfiguration وDeleteBehavior
using Microsoft.EntityFrameworkCore.Metadata.Builders; // عشان EntityTypeBuilder
using Restaurant.Domain.Entities;                     // عشان Reservation
using Restaurant.Infrastructure.Identity;             // عشان ApplicationUser

namespace Restaurant.Infrastructure.Data.Configurations; // مساحة اسم الـ Configurations

public class ReservationConfiguration : IEntityTypeConfiguration<Reservation> // إعدادات جدول Reservations
{
    public void Configure(EntityTypeBuilder<Reservation> builder)
    {
        builder.Property(r => r.UserId).IsRequired().HasMaxLength(450);          // صاحب الحجز
        builder.Property(r => r.CustomerName).IsRequired().HasMaxLength(100);    // اسم الشخص
        builder.Property(r => r.PhoneNumber).IsRequired().HasMaxLength(20);      // الموبايل
        builder.Property(r => r.SpecialRequest).HasMaxLength(500);               // الطلب الخاص

        builder.ToTable(t => t.HasCheckConstraint("CK_Reservations_Guests", "[GuestsCount] > 0")); // عدد الأشخاص أكبر من صفر

        builder.HasOne(r => r.Table)           // الحجز على طاولة واحدة
               .WithMany(t => t.Reservations)  // والطاولة عليها حجوزات كتير
               .HasForeignKey(r => r.TableId)  // المفتاح الأجنبي
               .OnDelete(DeleteBehavior.Restrict); // يمنع حذف طاولة عليها حجوزات

        builder.HasOne<ApplicationUser>()        // الحجز مرتبط بمستخدم
               .WithMany()                       // المستخدم عنده حجوزات كتير
               .HasForeignKey(r => r.UserId)     // المفتاح الأجنبي
               .OnDelete(DeleteBehavior.Restrict); // يمنع حذف مستخدم عنده حجوزات

        builder.HasIndex(r => new { r.TableId, r.ReservationDate }); // Index مركب لتسريع فحص تعارض المواعيد
        builder.HasIndex(r => r.UserId);                             // لتسريع جلب حجوزات عميل
    }
}