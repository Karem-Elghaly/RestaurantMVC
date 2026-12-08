using Restaurant.Application.DTOs; // عشان CategoryDto وMenuItemDto

namespace Restaurant.Web.ViewModels; // مساحة اسم الـ ViewModels

public class HomeViewModel // بيانات الصفحة الرئيسية
{
    public IReadOnlyList<CategoryDto> Categories { get; set; } = Array.Empty<CategoryDto>();   // التصنيفات
    public IReadOnlyList<MenuItemDto> PopularItems { get; set; } = Array.Empty<MenuItemDto>(); // الأصناف المميزة
}