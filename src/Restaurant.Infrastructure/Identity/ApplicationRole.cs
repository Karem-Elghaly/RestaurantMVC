using Microsoft.AspNetCore.Identity; // عشان IdentityRole

namespace Restaurant.Infrastructure.Identity; // مساحة اسم الـ Identity

// بنرث من IdentityRole عشان ناخد Id وName جاهزين
public class ApplicationRole : IdentityRole
{
    public string? Description { get; set; } // وصف الدور (اختياري)، مثال: "مدير النظام"

    // ثوابت لأسماء الأدوار، بنستخدمها بدل ما نكتب "Admin" كنص في كل مكان (بتمنع أخطاء الكتابة)
    public static class Names
    {
        public const string Admin = "Admin";        // المدير: صلاحيات كاملة
        public const string Staff = "Staff";        // الموظف: إدارة الطلبات والحجوزات
        public const string Customer = "Customer";  // العميل: الدور الافتراضي لأي مسجل جديد
    }
}