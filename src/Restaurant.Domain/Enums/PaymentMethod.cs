namespace Restaurant.Domain.Enums; // مساحة اسم الـ Enums

public enum PaymentMethod // طريقة الدفع
{
    CashOnDelivery = 0, // كاش عند الاستلام
    Stripe = 1          // دفع أونلاين بالفيزا عن طريق Stripe
}