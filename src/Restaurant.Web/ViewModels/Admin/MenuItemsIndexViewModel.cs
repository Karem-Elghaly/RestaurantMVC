using Restaurant.Application.Common; // عشان PagedList
using Restaurant.Application.DTOs;   // عشان MenuItemDto وCategoryDto

namespace Restaurant.Web.ViewModels.Admin; // مساحة اسم الـ ViewModels بتاعة الأدمن

public class MenuItemsIndexViewModel // بيانات قائمة الأصناف
{
    public PagedList<MenuItemDto> Items { get; set; } = null!;                               // أصناف الصفحة
    public IReadOnlyList<CategoryDto> Categories { get; set; } = Array.Empty<CategoryDto>(); // للفلتر
    public string? Search { get; set; }                                                      // نص البحث
    public int? CategoryId { get; set; }                                                     // فلتر التصنيف
}