namespace Restaurant.Web.ViewModels; // مساحة اسم الـ ViewModels

public class ReservationFormViewModel // فورم حجز الطاولة
{
    public string CustomerName { get; set; } = string.Empty; // اسم الشخص اللي هيحضر
    public string PhoneNumber { get; set; } = string.Empty;  // موبايل للتواصل
    public DateTime? Date { get; set; }                      // اليوم (من حقل التاريخ)
    public string? Time { get; set; }                        // الساعة (زي "19:30")، منفصلة عن اليوم
    public int GuestsCount { get; set; } = 2;                // عدد الأشخاص
    public string? SpecialRequest { get; set; }              // طلب خاص

    // الحقول دي بيملاها الـ Controller لعرض الفورم، مش بتتبعت من المتصفح
    public IReadOnlyList<string> TimeSlots { get; set; } = Array.Empty<string>(); // المواعيد المتاحة
    public DateTime MinDate { get; set; } // أول يوم ينفع نحجز فيه
    public DateTime MaxDate { get; set; } // آخر يوم ينفع نحجز فيه
}