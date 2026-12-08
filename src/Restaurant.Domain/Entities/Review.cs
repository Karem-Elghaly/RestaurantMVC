using Restaurant.Domain.Common; // عشان BaseEntity

namespace Restaurant.Domain.Entities; // مساحة اسم الـ Entities

public class Review : BaseEntity // تقييم عميل لصنف
{
    public string UserId { get; set; } = string.Empty; // صاحب التقييم

    public string UserName { get; set; } = string.Empty; // اسمه، بنخزنه عشان نعرضه من غير Join مع المستخدمين

    public int MenuItemId { get; set; } // المفتاح الأجنبي للصنف

    public MenuItem MenuItem { get; set; } = null!; // الصنف المُقيَّم

    public int Rating { get; set; } // عدد النجوم من 1 لـ 5 (هنتحقق منه في الـ Validator)

    public string? Comment { get; set; } // التعليق (اختياري)
}