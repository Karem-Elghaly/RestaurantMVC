using Microsoft.EntityFrameworkCore;                  // عشان IEntityTypeConfiguration
using Microsoft.EntityFrameworkCore.Metadata.Builders; // عشان EntityTypeBuilder
using Restaurant.Domain.Entities;                     // عشان Table

namespace Restaurant.Infrastructure.Data.Configurations; // مساحة اسم الـ Configurations

public class TableConfiguration : IEntityTypeConfiguration<Table> // إعدادات جدول Tables
{
    public void Configure(EntityTypeBuilder<Table> builder)
    {
        builder.ToTable(t => t.HasCheckConstraint("CK_Tables_Capacity", "[Capacity] > 0")); // السعة أكبر من صفر

        builder.HasIndex(t => t.Number).IsUnique().HasFilter("[IsDeleted] = 0"); // رقم الطاولة فريد
    }
}