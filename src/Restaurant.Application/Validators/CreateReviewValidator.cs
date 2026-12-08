using FluentValidation;              // عشان AbstractValidator
using Restaurant.Application.DTOs;   // عشان CreateReviewDto

namespace Restaurant.Application.Validators; // مساحة اسم الـ Validators

public class CreateReviewValidator : AbstractValidator<CreateReviewDto> // بنفحص فورم التقييم
{
    public CreateReviewValidator()
    {
        RuleFor(x => x.MenuItemId)                                         // الصنف
            .GreaterThan(0).WithMessage("Invalid menu item.");

        RuleFor(x => x.Rating)                                             // النجوم
            .InclusiveBetween(1, 5).WithMessage("Rating must be between 1 and 5 stars."); // نفس قيد الداتابيز

        RuleFor(x => x.Comment)                                            // التعليق
            .MaximumLength(1000).WithMessage("Comment cannot exceed 1000 characters.");
    }
}