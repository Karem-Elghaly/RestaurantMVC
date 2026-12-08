namespace Restaurant.Application.DTOs; // مساحة اسم الـ DTOs

public class MenuItemDto // بيانات الصنف للعرض في صفحات العميل
{
    public int Id { get; set; } // رقم الصنف

    public string Name { get; set; } = string.Empty; // الاسم

    public string Description { get; set; } = string.Empty; // الوصف

    public string? Ingredients { get; set; } // المكونات

    public decimal Price { get; set; } // السعر

    public string? ImageUrl { get; set; } // مسار الصورة

    public bool IsAvailable { get; set; } // متاح ولا لأ

    public int CategoryId { get; set; } // رقم التصنيف

    public string CategoryName { get; set; } = string.Empty; // اسم التصنيف (بيتجاب من العلاقة)

    public double AverageRating { get; set; } // متوسط التقييم من 0 لـ 5

    public int ReviewsCount { get; set; } // عدد التقييمات

    public bool IsFavorite { get; set; } // هل الصنف في مفضلة المستخدم الحالي
}