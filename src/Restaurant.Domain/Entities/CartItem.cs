using Restaurant.Domain.Common; // عشان BaseEntity

namespace Restaurant.Domain.Entities; // مساحة اسم الـ Entities

public class CartItem : BaseEntity // عنصر واحد داخل السلة
{
    public int CartId { get; set; } // المفتاح الأجنبي للسلة

    public Cart Cart { get; set; } = null!; // السلة اللي العنصر تابع لها

    public int MenuItemId { get; set; } // المفتاح الأجنبي للصنف

    public MenuItem MenuItem { get; set; } = null!; // الصنف نفسه

    public int Quantity { get; set; } = 1; // الكمية، الافتراضي 1
}