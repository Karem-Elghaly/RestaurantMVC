namespace Restaurant.Application.DTOs; // مساحة اسم الـ DTOs

public class PromoCodeDto // بيانات كود الخصم لشاشة الأدمن
{
    public int Id { get; set; } // 0 = إضافة جديدة

    public string Code { get; set; } = string.Empty; // الكود

    public decimal DiscountPercent { get; set; } // نسبة الخصم

    public DateTime ExpiryDate { get; set; } = DateTime.UtcNow.AddMonths(1); // الانتهاء، الافتراضي بعد شهر

    public int MaxUsage { get; set; } = 100; // أقصى استخدام، الافتراضي 100

    public int UsedCount { get; set; } // عدد مرات الاستخدام (للعرض فقط)

    public bool IsActive { get; set; } = true; // مفعّل؟
}