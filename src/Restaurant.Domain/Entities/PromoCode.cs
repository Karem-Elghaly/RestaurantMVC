using Restaurant.Domain.Common; // عشان BaseEntity

namespace Restaurant.Domain.Entities; // مساحة اسم الـ Entities

public class PromoCode : BaseEntity // كود خصم
{
    public string Code { get; set; } = string.Empty; // الكود نفسه زي "WELCOME10"

    public decimal DiscountPercent { get; set; } // نسبة الخصم من 1 لـ 100

    public DateTime ExpiryDate { get; set; } // تاريخ انتهاء الصلاحية

    public int MaxUsage { get; set; } // أقصى عدد مرات استخدام

    public int UsedCount { get; set; } // عدد مرات الاستخدام الفعلية

    public bool IsActive { get; set; } = true; // الأدمن يقدر يوقف الكود

    // الكود صالح لو: مفعّل، ما انتهاش، ولسه فيه استخدامات متبقية
    public bool IsValid => IsActive && ExpiryDate > DateTime.UtcNow && UsedCount < MaxUsage;
}