using Restaurant.Domain.Enums; // عشان OrderStatus وPaymentMethod وPaymentStatus

namespace Restaurant.Application.DTOs; // مساحة اسم الـ DTOs

public class OrderDto // الطلب كامل للعرض
{
    public int Id { get; set; } // رقم الطلب في الداتابيز

    public string OrderNumber { get; set; } = string.Empty; // رقم الطلب اللي بيشوفه العميل

    public string UserId { get; set; } = string.Empty; // صاحب الطلب (محتاجينه لـ SignalR عشان نبعت له الإشعار)

    public OrderStatus Status { get; set; } // حالة الطلب

    public PaymentMethod PaymentMethod { get; set; } // طريقة الدفع

    public PaymentStatus PaymentStatus { get; set; } // حالة الدفع

    public string DeliveryAddress { get; set; } = string.Empty; // العنوان

    public string PhoneNumber { get; set; } = string.Empty; // الموبايل

    public string? Notes { get; set; } // الملاحظات

    public decimal SubTotal { get; set; } // قبل الخصم

    public decimal DiscountAmount { get; set; } // الخصم

    public decimal Total { get; set; } // النهائي

    public DateTime CreatedAt { get; set; } // وقت إنشاء الطلب

    public List<OrderItemDto> Items { get; set; } = new(); // سطور الطلب

    public string? StripeSessionId { get; set; } // مرجع جلسة الدفع في Stripe، للاسترجاع من لوحة الأدمن فقط
}