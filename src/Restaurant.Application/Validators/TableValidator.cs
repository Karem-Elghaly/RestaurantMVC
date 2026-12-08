using FluentValidation;              // عشان AbstractValidator
using Restaurant.Application.DTOs;   // عشان TableDto

namespace Restaurant.Application.Validators; // مساحة اسم الـ Validators

public class TableValidator : AbstractValidator<TableDto> // بنفحص فورم الطاولة للأدمن
{
    public TableValidator()
    {
        RuleFor(x => x.Number)                                             // رقم الطاولة
            .GreaterThan(0).WithMessage("Table number must be greater than zero.");

        RuleFor(x => x.Capacity)                                           // السعة
            .InclusiveBetween(1, 20).WithMessage("Capacity must be between 1 and 20.");
    }
}