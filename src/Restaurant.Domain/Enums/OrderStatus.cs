namespace Restaurant.Domain.Enums; // مساحة اسم الـ Enums

public enum OrderStatus // حالات الطلب بالترتيب
{
    Pending = 0,          // الطلب اتسجل وبانتظار التأكيد
    Preparing = 1,        // المطبخ بيجهز الطلب
    OutForDelivery = 2,   // الطلب خرج مع الدليفري
    Delivered = 3,        // الطلب وصل للعميل
    Cancelled = 4         // الطلب اتلغى
}