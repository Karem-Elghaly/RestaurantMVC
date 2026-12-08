namespace Restaurant.Web.ViewModels; // مساحة اسم الـ ViewModels

public class PagerViewModel // بيانات شريط الترقيم، بيشتغل مع أي صفحة
{
    public int PageNumber { get; }              // الصفحة الحالية
    public int TotalPages { get; }              // عدد الصفحات
    public Func<int, string> PageUrl { get; }   // دالة بتبني رابط أي صفحة (الصفحة بتقرر الرابط، والشريط مش بيعرف حاجة عن الفلاتر)

    public PagerViewModel(int pageNumber, int totalPages, Func<int, string> pageUrl)
    {
        PageNumber = pageNumber;   // نخزن الصفحة الحالية
        TotalPages = totalPages;   // وعدد الصفحات
        PageUrl = pageUrl;         // ودالة بناء الرابط
    }
}