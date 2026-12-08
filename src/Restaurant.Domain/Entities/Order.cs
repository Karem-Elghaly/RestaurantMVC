using Restaurant.Domain.Common; // عشان BaseEntity
using Restaurant.Domain.Enums;  // عشان OrderStatus وPaymentStatus وPaymentMethod

namespace Restaurant.Domain.Entities; // مساحة اسم الـ Entities

public class Order : BaseEntity // طلب العميل
{
    public string OrderNumber { get; set; } = string.Empty; // رقم الطلب اللي بيظهر للعميل زي "ORD-20261026-001"

    public string UserId { get; set; } = string.Empty; // صاحب الطلب

    public OrderStatus Status { get; set; } = OrderStatus.Pending; // حالة الطلب، بتبدأ Pending

    public PaymentMethod PaymentMethod { get; set; } // كاش ولا Stripe

    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Pending; // حالة الدفع

    public string DeliveryAddress { get; set; } = string.Empty; // عنوان التوصيل

    public string PhoneNumber { get; set; } = string.Empty; // رقم موبايل العميل

    public string? Notes { get; set; } // ملاحظات العميل (اختياري)

    public decimal SubTotal { get; set; } // مجموع الأصناف قبل الخصم

    public decimal DiscountAmount { get; set; } // قيمة الخصم بالجنيه

    public decimal Total { get; set; } // الإجمالي النهائي بعد الخصم

    public int? PromoCodeId { get; set; } // كود الخصم المستخدم (اختياري)

    public PromoCode? PromoCode { get; set; } // Navigation للكود

    public string? StripeSessionId { get; set; } // معرف جلسة Stripe عشان نتحقق من الدفع

    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>(); // أصناف الطلب
}