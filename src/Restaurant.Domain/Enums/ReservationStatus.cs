
namespace Restaurant.Domain.Enums;

public enum ReservationStatus
{
    Pending = 0,   // الحجز في انتظار موافقة الأدمن
    Confirmed = 1, // تم تأكيد الحجز
    Rejected = 2,  // تم رفض الحجز
    Cancelled = 3, // تم إلغاء الحجز
    Completed = 4  // تمت الزيارة وانتهى الحجز
}
