using System.Linq.Expressions;       // عشان Expression<Func<...>>
using Restaurant.Application.DTOs;   // عشان MenuItemDto
using Restaurant.Domain.Entities;    // عشان MenuItem

namespace Restaurant.Application.Mappings; // مساحة اسم الـ Mappings

// ليه كلاس منفصل ومش Mapperly؟ لأن MenuItemDto فيها حقول محسوبة (متوسط التقييم، هل مفضل...)
// ولازم تتحسب جوه الـ SQL نفسه (Projection) بدل ما نجيب كل التقييمات في الذاكرة ونحسبها
public static class MenuItemProjections
{
    // بترجع Expression (مش دالة عادية) عشان EF Core يترجمها لـ SQL ويجيب الأعمدة المطلوبة بس
    public static Expression<Func<MenuItem, MenuItemDto>> ToDto(string? userId) => m => new MenuItemDto
    {
        Id = m.Id,                       // رقم الصنف
        Name = m.Name,                   // الاسم
        Description = m.Description,     // الوصف
        Ingredients = m.Ingredients,     // المكونات
        Price = m.Price,                 // السعر
        ImageUrl = m.ImageUrl,           // الصورة
        IsAvailable = m.IsAvailable,     // متاح؟
        CategoryId = m.CategoryId,       // رقم التصنيف
        CategoryName = m.Category.Name,  // اسم التصنيف (EF هيعمل Join تلقائي)

        // متوسط النجوم: بنحول لـ double? عشان لو مفيش تقييمات الـ Average يرجع null بدل ما يرمي Exception، وبعدها ?? 0
        AverageRating = m.Reviews.Average(r => (double?)r.Rating) ?? 0,

        ReviewsCount = m.Reviews.Count(), // عدد التقييمات (الـ Query Filter بيستبعد المحذوف تلقائي)

        // هل الصنف في مفضلة المستخدم الحالي؟ لو مفيش مستخدم (ضيف) تبقى false
        IsFavorite = userId != null && m.Favorites.Any(f => f.UserId == userId)
    };
}