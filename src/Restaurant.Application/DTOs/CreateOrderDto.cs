using Restaurant.Domain.Enums; // عشان PaymentMethod

namespace Restaurant.Application.DTOs; // مساحة اسم الـ DTOs

public class CreateOrderDto // بيانات صفحة الـ Checkout
{
    public string DeliveryAddress { get; set; } = string.Empty; // عنوان التوصيل

    public string PhoneNumber { get; set; } = string.Empty; // رقم الموبايل

    public string? Notes { get; set; } // ملاحظات (اختياري)

    public PaymentMethod PaymentMethod { get; set; } // كاش ولا Stripe

    public string? PromoCode { get; set; } // كود الخصم (اختياري)
}