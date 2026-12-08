using Restaurant.Application.Common; // عشان Result
using Restaurant.Application.DTOs;   // عشان DTOs

namespace Restaurant.Application.Interfaces.Services; // مساحة اسم عقود الـ Services

public interface IReviewService // عقد التعامل مع التقييمات
{
    Task<Result> AddAsync(string userId, string userName, CreateReviewDto dto); // أضف تقييم (بشرط يكون طلب الصنف ومقيّمهوش قبل كده)

    Task<bool> CanReviewAsync(string userId, int menuItemId); // هل المستخدم مسموحله يقيّم الصنف ده؟ (عشان نظهر أو نخفي الفورم)

    Task<IReadOnlyList<ReviewDto>> GetByMenuItemAsync(int menuItemId); // تقييمات صنف

    Task<Result> DeleteAsync(int reviewId); // حذف تقييم (للأدمن)
}