using FluentValidation;              // عشان AbstractValidator
using Restaurant.Application.DTOs;   // عشان PromoCodeDto

namespace Restaurant.Application.Validators; // مساحة اسم الـ Validators

public class PromoCodeValidator : AbstractValidator<PromoCodeDto> // بنفحص فورم الأدمن
{
    public PromoCodeValidator()
    {
        RuleFor(x => x.Code)                                               // الكود
            .NotEmpty().WithMessage("Code is required.")
            .MaximumLength(50).WithMessage("Code cannot exceed 50 characters.")
            .Matches(@"^[A-Za-z0-9_-]+$").WithMessage("Use letters, digits, '-' or '_' only."); // من غير مسافات أو رموز غريبة

        RuleFor(x => x.DiscountPercent)                                    // نسبة الخصم
            .InclusiveBetween(1m, 100m).WithMessage("Discount must be between 1 and 100."); // m = decimal

        RuleFor(x => x.MaxUsage)                                           // أقصى استخدام
            .GreaterThan(0).WithMessage("Max usage must be greater than zero.");

        RuleFor(x => x.ExpiryDate)                                         // تاريخ الانتهاء
            .Must(d => d.Date >= DateTime.UtcNow.Date)                     // مش في الماضي
            .When(x => x.Id == 0)                                          // بنطبق القاعدة عند الإضافة بس، عشان نقدر نعدّل كود قديم منتهي
            .WithMessage("Expiry date cannot be in the past.");
    }
}