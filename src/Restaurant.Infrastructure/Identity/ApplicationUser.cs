using Microsoft.AspNetCore.Identity; // عشان IdentityUser

namespace Restaurant.Infrastructure.Identity; // مساحة اسم الـ Identity

// بنرث من IdentityUser عشان ناخد Email وPasswordHash وUserName وغيرهم جاهزين
public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty; // الاسم الكامل للمستخدم

    public string? Address { get; set; } // العنوان الافتراضي (اختياري)، بنستخدمه لتعبئة الـ Checkout تلقائي

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow; // تاريخ إنشاء الحساب
}