namespace Restaurant.Application.DTOs; // مساحة اسم الـ DTOs

public class CartItemDto // سطر واحد في السلة للعرض
{
    public int Id { get; set; } // رقم سطر السلة (CartItem.Id)

    public int MenuItemId { get; set; } // رقم الصنف

    public string Name { get; set; } = string.Empty; // اسم الصنف

    public string? ImageUrl { get; set; } // صورة الصنف

    public decimal UnitPrice { get; set; } // سعر الوحدة الحالي

    public int Quantity { get; set; } // الكمية

    public decimal LineTotal => UnitPrice * Quantity; // إجمالي السطر
}