
namespace Restaurant.Infrastructure.Data.Seed;

// إعدادات البيانات الأولية
public record SeedOptions(
    string? AdminEmail,
    string? AdminPassword,
    bool IncludeDemoData,
    bool IncludeBulkData = false
);
