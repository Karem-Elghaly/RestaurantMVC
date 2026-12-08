namespace Restaurant.Application.Common; // مساحة اسم الأدوات المشتركة

// قائمة مقسّمة صفحات: بتشيل عناصر الصفحة الحالية ومعلومات الترقيم
public class PagedList<T>
{
    public IReadOnlyList<T> Items { get; } // عناصر الصفحة الحالية بس (للقراءة فقط)

    public int PageNumber { get; } // رقم الصفحة الحالية

    public int PageSize { get; } // عدد العناصر في الصفحة الواحدة

    public int TotalCount { get; } // العدد الكلي للعناصر في كل الصفحات

    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize); // عدد الصفحات الكلي (بنقرّب لفوق)

    public bool HasPrevious => PageNumber > 1; // في صفحة قبل دي ولا لأ

    public bool HasNext => PageNumber < TotalPages; // في صفحة بعد دي ولا لأ

    // الـ Constructor: بياخد العناصر وإجمالي العدد ورقم الصفحة وحجمها
    public PagedList(IReadOnlyList<T> items, int totalCount, int pageNumber, int pageSize)
    {
        Items = items;            // نخزن عناصر الصفحة
        TotalCount = totalCount;  // نخزن العدد الكلي
        PageNumber = pageNumber;  // نخزن رقم الصفحة
        PageSize = pageSize;      // نخزن حجم الصفحة
    }
}