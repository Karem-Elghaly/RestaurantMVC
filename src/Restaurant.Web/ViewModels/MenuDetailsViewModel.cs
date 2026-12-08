using Restaurant.Application.DTOs; // عشان MenuItemDto وReviewDto

namespace Restaurant.Web.ViewModels; // مساحة اسم الـ ViewModels

public class MenuDetailsViewModel // بيانات صفحة تفاصيل الصنف
{
    public MenuItemDto Item { get; set; } = null!;                                      // الصنف
    public IReadOnlyList<ReviewDto> Reviews { get; set; } = Array.Empty<ReviewDto>();   // تقييماته
    public bool CanReview { get; set; }                                                 // المستخدم الحالي مسموحله يقيّم؟
}