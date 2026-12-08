namespace Restaurant.Application.DTOs; // مساحة اسم الـ DTOs

public class CreateReservationDto // بيانات حجز جديد (العميل مش بيختار الطاولة، الـ Service بتختارها)
{
    public string CustomerName { get; set; } = string.Empty; // الاسم

    public string PhoneNumber { get; set; } = string.Empty; // الموبايل

    public DateTime ReservationDate { get; set; } // الموعد المطلوب

    public int GuestsCount { get; set; } // عدد الأشخاص

    public string? SpecialRequest { get; set; } // طلب خاص (اختياري)
}