namespace Restaurant.Web.ViewModels.Admin; // مساحة اسم الـ ViewModels بتاعة الأدمن

public class UserRowViewModel // صف مستخدم في الجدول
{
    public string Id { get; set; } = string.Empty;        // رقم المستخدم
    public string FullName { get; set; } = string.Empty;  // الاسم
    public string Email { get; set; } = string.Empty;     // الإيميل
    public string Role { get; set; } = string.Empty;      // الدور الأعلى للمستخدم
    public DateTime CreatedAt { get; set; }               // تاريخ إنشاء الحساب
    public bool IsLocked { get; set; }                    // مقفول (مؤقت أو معطّل)؟
    public bool IsDisabled { get; set; }                  // معطّل بقرار الأدمن؟
    public bool IsCurrentUser { get; set; }               // ده الأدمن نفسه اللي بيتصفح؟
}

public class UsersIndexViewModel // صفحة المستخدمين
{
    public IReadOnlyList<UserRowViewModel> Users { get; set; } = Array.Empty<UserRowViewModel>(); // صفوف الصفحة
    public IReadOnlyList<string> Roles { get; set; } = Array.Empty<string>();                     // الأدوار المتاحة للاختيار
    public string? Search { get; set; }                                                           // نص البحث
    public int PageNumber { get; set; }                                                           // الصفحة الحالية
    public int TotalPages { get; set; }                                                           // عدد الصفحات
    public int TotalCount { get; set; }                                                           // عدد المستخدمين الكلي
}