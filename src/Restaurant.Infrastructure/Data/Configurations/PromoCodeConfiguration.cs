using Microsoft.EntityFrameworkCore;                  // عشان IEntityTypeConfiguration
using Microsoft.EntityFrameworkCore.Metadata.Builders; // عشان EntityTypeBuilder
using Restaurant.Domain.Entities;                     // عشان PromoCode

namespace Restaurant.Infrastructure.Data.Configurations; // مساحة اسم الـ Configurations

public class PromoCodeConfiguration : IEntityTypeConfiguration<PromoCode> // إعدادات جدول PromoCodes
{
    public void Configure(EntityTypeBuilder<PromoCode> builder)
    {
        builder.Property(p => p.Code).IsRequired().HasMaxLength(50); // الكود مطلوب وأقصى 50
        builder.Property(p => p.DiscountPercent).HasPrecision(5, 2); // النسبة زي 15.50

        builder.Ignore(p => p.IsValid); // خاصية محسوبة، منعمللهاش عمود

        builder.ToTable(t => t.HasCheckConstraint(
            "CK_PromoCodes_Discount", "[DiscountPercent] > 0 AND [DiscountPercent] <= 100")); // النسبة بين 0 و100

        builder.HasIndex(p => p.Code).IsUnique().HasFilter("[IsDeleted] = 0"); // الكود فريد
    }
}