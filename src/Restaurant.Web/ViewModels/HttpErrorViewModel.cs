namespace Restaurant.Web.ViewModels; // مساحة اسم الـ ViewModels

public class HttpErrorViewModel // بيانات صفحة الخطأ (404 / 403 / 500)
{
    public int Code { get; set; }                        // كود الحالة
    public string Title { get; set; } = string.Empty;    // العنوان
    public string Message { get; set; } = string.Empty;  // الرسالة الموجهة للمستخدم
}