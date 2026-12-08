using Restaurant.Application.Common; // عشان PagedList
using Restaurant.Application.DTOs;   // عشان MenuItemDto وCategoryDto

namespace Restaurant.Web.ViewModels; // مساحة اسم الـ ViewModels

public class MenuIndexViewModel // بيانات صفحة المنيو
{
    public PagedList<MenuItemDto> Items { get; set; } = null!;                                 // أصناف الصفحة الحالية مع بيانات الترقيم
    public IReadOnlyList<CategoryDto> Categories { get; set; } = Array.Empty<CategoryDto>();   // التصنيفات لتابات الفلترة
    public string? Search { get; set; }                                                        // نص البحث الحالي
    public int? CategoryId { get; set; }                                                       // التصنيف المختار
    public string? Sort { get; set; }                                                          // الترتيب الحالي (null = الافتراضي)

    public bool HasFilters => !string.IsNullOrWhiteSpace(Search) || CategoryId.HasValue;       // في فلتر مفعّل؟
}