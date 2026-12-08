using Restaurant.Application.Common; // عشان Result
using Restaurant.Application.DTOs;   // عشان PromoCodeDto

namespace Restaurant.Application.Interfaces.Services;

// نتيجة التحقق من الكود: رقمه ونسبته وقيمة الخصم المحسوبة
public record PromoValidationResult(
    int PromoCodeId,
    decimal DiscountPercent,
    decimal DiscountAmount);

public interface IPromoCodeService
{
    // اتأكد إن الكود صالح واحسب الخصم، مع منع نفس الحساب من استخدامه مرتين
    Task<Result<PromoValidationResult>> ValidateAsync(
        string code,
        decimal subTotal,
        string? userId = null);

    Task<IReadOnlyList<PromoCodeDto>> GetAllAsync(); // كل الأكواد للأدمن

    Task<Result<int>> SaveAsync(PromoCodeDto dto); // إضافة (Id=0) أو تعديل كود

    Task<Result> ToggleActiveAsync(int id); // فعّل أو أوقف كود

    Task<Result> DeleteAsync(int id); // احذف كود
}