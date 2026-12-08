namespace Restaurant.Application.DTOs; // مساحة اسم الـ DTOs

public class OrderItemDto // سطر في الطلب للعرض
{
    public int MenuItemId { get; set; } // رقم الصنف

    public string ItemName { get; set; } = string.Empty; // اسم الصنف وقت الطلب

    public decimal UnitPrice { get; set; } // السعر وقت الطلب

    public int Quantity { get; set; } // الكمية

    public decimal LineTotal => UnitPrice * Quantity; // إجمالي السطر بيتحسب في الـ DTO، فالـ Projection مش محتاجة تترجمه لـ SQL
}