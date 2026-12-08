using System.ComponentModel.DataAnnotations; // عشان Attributes التحقق

namespace Restaurant.Web.ViewModels; // مساحة اسم الـ ViewModels

public class LoginViewModel // بيانات فورم تسجيل الدخول
{
    [Required(ErrorMessage = "Email is required.")]               // مطلوب
    [EmailAddress(ErrorMessage = "Enter a valid email address.")] // صيغة إيميل
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    [DataType(DataType.Password)]                                 // الحقل بيظهر نجوم
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Remember me")]                               // النص جنب الـ Checkbox
    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }                        // الصفحة اللي كان رايحلها قبل ما يتحول للـ Login
}