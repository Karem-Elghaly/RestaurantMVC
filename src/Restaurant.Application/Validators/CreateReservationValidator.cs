using FluentValidation;              // عشان AbstractValidator
using Restaurant.Application.DTOs;   // عشان CreateReservationDto

namespace Restaurant.Application.Validators; // مساحة اسم الـ Validators

public class CreateReservationValidator : AbstractValidator<CreateReservationDto> // بنفحص فورم الحجز
{
    public CreateReservationValidator()
    {
        RuleFor(x => x.CustomerName)                                       // الاسم
            .NotEmpty().WithMessage("Name is required.")
            .MaximumLength(100).WithMessage("Name cannot exceed 100 characters.");

        RuleFor(x => x.PhoneNumber)                                        // الموبايل
            .NotEmpty().WithMessage("Phone number is required.")
            .Matches(@"^(\+20|0)?1[0125][0-9]{8}$")                        // نفس Regex الموبايل المصري
            .WithMessage("Enter a valid Egyptian mobile number, e.g. 01012345678.");

        RuleFor(x => x.ReservationDate)                                    // الموعد
            .NotEqual(default(DateTime)).WithMessage("Please choose a date and time."); // مش القيمة الافتراضية

        RuleFor(x => x.GuestsCount)                                        // عدد الأشخاص
            .InclusiveBetween(1, 20).WithMessage("Guests must be between 1 and 20.");

        RuleFor(x => x.SpecialRequest)                                     // الطلب الخاص
            .MaximumLength(500).WithMessage("Special request cannot exceed 500 characters.");
    }
}