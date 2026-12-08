namespace Restaurant.Domain.Enums; // مساحة اسم الـ Enums

public enum PaymentStatus // حالة الدفع
{
    Pending = 0,   // لسه متدفعش (كاش عند الاستلام أو Stripe لسه مكتملش)
    Paid = 1,      // اتدفع بنجاح
    Failed = 2,    // عملية الدفع فشلت
    Refunded = 3   // الفلوس اترجعت للعميل
}