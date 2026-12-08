using FluentValidation;              // عشان AbstractValidator
using Restaurant.Application.DTOs;   // عشان CreateOrderDto

namespace Restaurant.Application.Validators; // مساحة اسم الـ Validators

public class CreateOrderValidator : AbstractValidator<CreateOrderDto> // بنفحص بيانات الـ Checkout
{
    public CreateOrderValidator()
    {
        RuleFor(x => x.DeliveryAddress)                                    // العنوان
            .NotEmpty().WithMessage("Delivery address is required.")
            .MaximumLength(300).WithMessage("Address cannot exceed 300 characters."); // نفس طول عمود الداتابيز

        RuleFor(x => x.PhoneNumber)                                        // الموبايل
            .NotEmpty().WithMessage("Phone number is required.")
            // Regex للموبايل المصري: اختياري +20 أو 0، بعدين 1، بعدين 0 أو 1 أو 2 أو 5، بعدين 8 أرقام
            .Matches(@"^(\+20|0)?1[0125][0-9]{8}$")
            .WithMessage("Enter a valid Egyptian mobile number, e.g. 01012345678.");

        RuleFor(x => x.Notes)                                              // الملاحظات اختيارية
            .MaximumLength(500).WithMessage("Notes cannot exceed 500 characters.");

        RuleFor(x => x.PaymentMethod)                                      // طريقة الدفع
            .IsInEnum().WithMessage("Invalid payment method."); // لازم تكون قيمة موجودة في الـ Enum

        RuleFor(x => x.PromoCode)                                          // كود الخصم اختياري
            .MaximumLength(50).WithMessage("Promo code is too long.");
    }
}