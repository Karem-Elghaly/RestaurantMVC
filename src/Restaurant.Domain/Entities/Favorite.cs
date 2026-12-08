using Restaurant.Domain.Common; // عشان BaseEntity

namespace Restaurant.Domain.Entities; // مساحة اسم الـ Entities

public class Favorite : BaseEntity // صنف مفضل عند مستخدم
{
    public string UserId { get; set; } = string.Empty; // المستخدم

    public int MenuItemId { get; set; } // المفتاح الأجنبي للصنف

    public MenuItem MenuItem { get; set; } = null!; // الصنف المفضل
}