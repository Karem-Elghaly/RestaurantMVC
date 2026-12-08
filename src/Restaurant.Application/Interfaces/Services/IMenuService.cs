using Restaurant.Application.Common; // عشان Result وPagedList
using Restaurant.Application.DTOs;   // عشان الـ DTOs

namespace Restaurant.Application.Interfaces.Services; // مساحة اسم عقود الـ Services

public interface IMenuService // عقد التعامل مع المنيو
{
    // جيب المنيو بالبحث والفلترة والترتيب والـ Pagination
    Task<PagedList<MenuItemDto>> GetMenuAsync(
        string? search,        // نص البحث في الاسم والوصف (اختياري)
        int? categoryId,       // فلتر التصنيف (اختياري)
        string? sortBy,        // الترتيب: price_asc / price_desc / rating / newest
        int pageNumber,        // رقم الصفحة
        int pageSize,          // حجم الصفحة
        string? userId = null  // لو المستخدم مسجل نحدد الأصناف اللي في مفضلته
    );

    Task<MenuItemDto> GetByIdAsync(int id, string? userId = null); // تفاصيل صنف، وبترمي NotFoundException لو مش موجود

    Task<IReadOnlyList<MenuItemDto>> GetPopularAsync(int count); // أشهر أصناف للصفحة الرئيسية (بالتقييم)

    Task<CreateMenuItemDto> GetForEditAsync(int id); // بيانات الصنف في شكل جاهز لفورم التعديل

    Task<Result<int>> CreateAsync(CreateMenuItemDto dto); // إضافة صنف وبيرجع Id الجديد

    Task<Result> UpdateAsync(CreateMenuItemDto dto); // تعديل صنف

    Task<Result> DeleteAsync(int id); // حذف صنف (Soft Delete)
}