using System.ComponentModel.DataAnnotations; // عشان Attributes التحقق

namespace Restaurant.Web.ViewModels; // مساحة اسم الـ ViewModels

public class ProfileViewModel // بيانات صفحة البروفايل
{
    public string Email { get; set; } = string.Empty; // للعرض فقط، مبنسمحش بتغييره

    [Required(ErrorMessage = "Full name is required.")]
    [StringLength(100, ErrorMessage = "Name cannot exceed 100 characters.")]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [RegularExpression(@"^(\+20|0)?1[0125][0-9]{8}$", ErrorMessage = "Enter a valid Egyptian mobile number.")]
    [Display(Name = "Phone number")]
    public string? PhoneNumber { get; set; }

    [StringLength(300, ErrorMessage = "Address cannot exceed 300 characters.")]
    [Display(Name = "Default delivery address")]
    public string? Address { get; set; } // بنستخدمه نملا بيه الـ Checkout تلقائي
}