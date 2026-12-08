namespace Restaurant.Application.DTOs; // مساحة اسم الـ DTOs

public class CreateMenuItemDto // البيانات اللي الأدمن بيدخلها لإضافة أو تعديل صنف
{
    public int Id { get; set; } // 0 = إضافة جديدة، أكبر من 0 = تعديل صنف موجود

    public string Name { get; set; } = string.Empty; // الاسم

    public string Description { get; set; } = string.Empty; // الوصف

    public string? Ingredients { get; set; } // المكونات

    public decimal Price { get; set; } // السعر

    public string? ImageUrl { get; set; } // مسار الصورة (الـ Controller هو اللي يرفع الملف ويحط المسار هنا)

    public bool IsAvailable { get; set; } = true; // متاح؟ الافتراضي نعم

    public int CategoryId { get; set; } // رقم التصنيف المختار
}