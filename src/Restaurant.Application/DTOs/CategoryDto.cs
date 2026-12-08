namespace Restaurant.Application.DTOs; // مساحة اسم الـ DTOs

public class CategoryDto // بيانات التصنيف للعرض وللإضافة والتعديل
{
    public int Id { get; set; } // رقم التصنيف، بيكون 0 لما نضيف تصنيف جديد

    public string Name { get; set; } = string.Empty; // اسم التصنيف

    public string? Description { get; set; } // الوصف (اختياري)

    public string? ImageUrl { get; set; } // مسار الصورة (اختياري)

    public int DisplayOrder { get; set; } // ترتيب الظهور

    public int ItemsCount { get; set; } // عدد الأصناف جوه التصنيف، للعرض فقط
}