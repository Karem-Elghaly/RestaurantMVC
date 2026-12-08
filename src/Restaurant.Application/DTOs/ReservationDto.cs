using Restaurant.Domain.Enums; // عشان ReservationStatus

namespace Restaurant.Application.DTOs; // مساحة اسم الـ DTOs

public class ReservationDto // الحجز للعرض
{
    public int Id { get; set; } // رقم الحجز

    public string CustomerName { get; set; } = string.Empty; // اسم الشخص

    public string PhoneNumber { get; set; } = string.Empty; // الموبايل

    public int TableId { get; set; } // رقم الطاولة في الداتابيز

    public int TableNumber { get; set; } // رقم الطاولة اللي بيشوفه العميل

    public DateTime ReservationDate { get; set; } // موعد الحجز

    public int GuestsCount { get; set; } // عدد الأشخاص

    public string? SpecialRequest { get; set; } // طلب خاص

    public ReservationStatus Status { get; set; } // حالة الحجز
}