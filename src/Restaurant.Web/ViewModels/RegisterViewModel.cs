using System.ComponentModel.DataAnnotations; // عشان Attributes التحقق

namespace Restaurant.Web.ViewModels; // مساحة اسم الـ ViewModels

public class RegisterViewModel // بيانات فورم إنشاء حساب
{
    [Required(ErrorMessage = "Full name is required.")]
    [StringLength(100, ErrorMessage = "Name cannot exceed 100 characters.")]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    public string Email { get; set; } = string.Empty;

    [RegularExpression(@"^(\+20|0)?1[0125][0-9]{8}$", ErrorMessage = "Enter a valid Egyptian mobile number.")] // اختياري، بس لو اتكتب لازم يكون صح
    [Display(Name = "Phone number")]
    public string? PhoneNumber { get; set; }

    [Required(ErrorMessage = "Password is required.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please confirm your password.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Passwords do not match.")] // لازم تطابق حقل الباسورد
    [Display(Name = "Confirm password")]
    public string ConfirmPassword { get; set; } = string.Empty;
}