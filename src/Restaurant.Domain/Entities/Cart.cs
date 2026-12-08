using Restaurant.Domain.Common; // عشان BaseEntity

namespace Restaurant.Domain.Entities; // مساحة اسم الـ Entities

public class Cart : BaseEntity // سلة المشتريات
{
    public string UserId { get; set; } = string.Empty; // معرف المستخدم (string لأن Identity بيستخدم GUID كنص)

    public ICollection<CartItem> Items { get; set; } = new List<CartItem>(); // العناصر الموجودة في السلة

    // الإجمالي بيتحسب لحظياً ومش بيتخزن (لازم نعمل Include لـ MenuItem عند الجلب)
    public decimal Total => Items.Sum(i => i.Quantity * i.MenuItem.Price);
}