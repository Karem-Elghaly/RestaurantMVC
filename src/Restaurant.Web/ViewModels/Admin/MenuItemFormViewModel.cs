using Restaurant.Application.DTOs; // عشان CreateMenuItemDto وCategoryDto

namespace Restaurant.Web.ViewModels.Admin; // مساحة اسم الـ ViewModels بتاعة الأدمن

public class MenuItemFormViewModel // فورم إضافة وتعديل صنف
{
    public CreateMenuItemDto Form { get; set; } = new();                                      // بيانات الصنف
    public IFormFile? Image { get; set; }                                                     // الصورة المرفوعة (اختيارية)
    public bool RemoveImage { get; set; }                                                     // مسح الصورة الحالية؟
    public IReadOnlyList<CategoryDto> Categories { get; set; } = Array.Empty<CategoryDto>();  // قائمة الأقسام للاختيار
    public string? CurrentImageUrl { get; set; }                                              // الصورة الحالية للعرض (بتتجاب من الداتابيز مش من الفورم)

    public bool IsEdit => Form.Id > 0; // تعديل ولا إضافة
}