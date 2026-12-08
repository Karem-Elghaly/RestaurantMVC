using FluentValidation.Results;                 // عشان ValidationResult
using Microsoft.AspNetCore.Mvc.ModelBinding;    // عشان ModelStateDictionary

namespace Restaurant.Web.Extensions; // مساحة اسم الـ Extensions

public static class ValidationExtensions // جسر بين FluentValidation وـ ModelState بتاع MVC
{
    // بينقل أخطاء FluentValidation لـ ModelState، فالـ Tag Helpers (asp-validation-for) تعرضها جنب الحقول
    public static void AddToModelState(this ValidationResult result, ModelStateDictionary modelState, string? prefix = null)
    {
        foreach (var error in result.Errors) // لكل خطأ
        {
            // لو الحقل جوه Object في الـ ViewModel (زي Form.DeliveryAddress) لازم المفتاح يبقى بنفس الاسم اللي في الـ HTML
            var key = string.IsNullOrEmpty(prefix) ? error.PropertyName : $"{prefix}.{error.PropertyName}";
            modelState.AddModelError(key, error.ErrorMessage);
        }
    }
}