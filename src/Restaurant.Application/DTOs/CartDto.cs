namespace Restaurant.Application.DTOs; // مساحة اسم الـ DTOs

public class CartDto // السلة كاملة للعرض
{
    public int Id { get; set; } // رقم السلة

    public List<CartItemDto> Items { get; set; } = new(); // سطور السلة

    public decimal Total => Items.Sum(i => i.LineTotal); // الإجمالي = مجموع إجماليات السطور

    public int ItemsCount => Items.Sum(i => i.Quantity); // عدد القطع الكلي (بيظهر على أيقونة السلة)
}