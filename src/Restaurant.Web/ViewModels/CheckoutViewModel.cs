using Restaurant.Application.DTOs; // عشان CartDto وCreateOrderDto

namespace Restaurant.Web.ViewModels; // مساحة اسم الـ ViewModels

public class CheckoutViewModel // بيانات صفحة إتمام الطلب
{
    public CartDto Cart { get; set; } = new();           // السلة (للملخص)
    public CreateOrderDto Form { get; set; } = new();    // بيانات الفورم (التوصيل والدفع وكود الخصم)
    public bool OnlinePaymentEnabled { get; set; }       // الدفع بالكارت متاح؟ (لو مفتاح Stripe موجود)
}