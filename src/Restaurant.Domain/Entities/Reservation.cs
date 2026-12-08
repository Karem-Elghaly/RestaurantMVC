using Restaurant.Domain.Common; // عشان BaseEntity
using Restaurant.Domain.Enums;  // عشان ReservationStatus

namespace Restaurant.Domain.Entities; // مساحة اسم الـ Entities

public class Reservation : BaseEntity // حجز طاولة
{
    public string UserId { get; set; } = string.Empty; // صاحب الحجز

    public string CustomerName { get; set; } = string.Empty; // اسم الشخص اللي هيحضر

    public string PhoneNumber { get; set; } = string.Empty; // رقم للتواصل

    public int TableId { get; set; } // المفتاح الأجنبي للطاولة

    public Table Table { get; set; } = null!; // الطاولة المحجوزة

    public DateTime ReservationDate { get; set; } // تاريخ ووقت الحجز

    public int GuestsCount { get; set; } // عدد الأشخاص

    public string? SpecialRequest { get; set; } // طلب خاص زي "عيد ميلاد" (اختياري)

    public ReservationStatus Status { get; set; } = ReservationStatus.Pending; // بتبدأ Pending لحد ما الأدمن يرد
}