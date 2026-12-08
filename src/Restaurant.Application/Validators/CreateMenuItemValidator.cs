using FluentValidation;              // عشان AbstractValidator
using Restaurant.Application.DTOs;   // عشان CreateMenuItemDto

namespace Restaurant.Application.Validators; // مساحة اسم الـ Validators

// بنرث من AbstractValidator<النوع اللي بنفحصه>
public class CreateMenuItemValidator : AbstractValidator<CreateMenuItemDto>
{
    public CreateMenuItemValidator() // القواعد بتتكتب في الـ Constructor
    {
        RuleFor(x => x.Name)                                  // قاعدة على الاسم
            .NotEmpty().WithMessage("Name is required.")     // مش فاضي
            .MaximumLength(150).WithMessage("Name cannot exceed 150 characters."); // نفس طول عمود الداتابيز

        RuleFor(x => x.Description)                           // قاعدة على الوصف
            .NotEmpty().WithMessage("Description is required.")
            .MaximumLength(1000).WithMessage("Description cannot exceed 1000 characters.");

        RuleFor(x => x.Ingredients)                           // المكونات اختيارية بس لو موجودة لها حد أقصى
            .MaximumLength(500).WithMessage("Ingredients cannot exceed 500 characters.");

        RuleFor(x => x.ImageUrl)                              // مسار الصورة
            .MaximumLength(300).WithMessage("Image path is too long.");

        RuleFor(x => x.Price)                                 // قاعدة على السعر
            .GreaterThan(0).WithMessage("Price must be greater than zero.")       // أكبر من صفر (نفس قيد الداتابيز)
            .LessThanOrEqualTo(100000).WithMessage("Price is unrealistically high."); // حد أقصى منطقي

        RuleFor(x => x.CategoryId)                            // قاعدة على التصنيف
            .GreaterThan(0).WithMessage("Please choose a category."); // لازم يختار تصنيف
    }
}