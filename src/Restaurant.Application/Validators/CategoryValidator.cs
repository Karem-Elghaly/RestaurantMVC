using FluentValidation;              // عشان AbstractValidator
using Restaurant.Application.DTOs;   // عشان CategoryDto

namespace Restaurant.Application.Validators; // مساحة اسم الـ Validators

public class CategoryValidator : AbstractValidator<CategoryDto> // بنفحص CategoryDto
{
    public CategoryValidator()
    {
        RuleFor(x => x.Name)                                   // الاسم
            .NotEmpty().WithMessage("Category name is required.")
            .MaximumLength(100).WithMessage("Name cannot exceed 100 characters.");

        RuleFor(x => x.Description)                            // الوصف اختياري بحد أقصى
            .MaximumLength(500).WithMessage("Description cannot exceed 500 characters.");

        RuleFor(x => x.DisplayOrder)                           // ترتيب الظهور
            .GreaterThanOrEqualTo(0).WithMessage("Display order cannot be negative.");
    }
}