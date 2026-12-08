using Restaurant.Domain.Common; // عشان نستخدم BaseEntity

namespace Restaurant.Domain.Entities; // مساحة اسم الـ Entities

public class Category : BaseEntity // تصنيف في المنيو، وبيرث Id وCreatedAt وغيرهم
{
    public string Name { get; set; } = string.Empty; // اسم التصنيف، string.Empty عشان نتجنب null

    public string? Description { get; set; } // وصف اختياري

    public string? ImageUrl { get; set; } // مسار صورة التصنيف (اختياري)

    public int DisplayOrder { get; set; } // ترتيب ظهور التصنيف في الصفحة

    public ICollection<MenuItem> MenuItems { get; set; } = new List<MenuItem>(); // الأصناف تحت التصنيف (One-to-Many)
}