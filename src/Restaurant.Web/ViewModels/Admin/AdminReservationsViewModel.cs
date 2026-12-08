using Restaurant.Application.DTOs; // عشان ReservationDto
using Restaurant.Domain.Enums;     // عشان ReservationStatus

namespace Restaurant.Web.ViewModels.Admin; // مساحة اسم الـ ViewModels بتاعة الأدمن

public class AdminReservationsViewModel // قائمة الحجوزات للأدمن
{
    public IReadOnlyList<ReservationDto> Upcoming { get; set; } = Array.Empty<ReservationDto>(); // الجاية، الأقرب أول
    public IReadOnlyList<ReservationDto> Past { get; set; } = Array.Empty<ReservationDto>();     // اللي عدت، الأحدث أول
    public int PastTotal { get; set; }                                                           // عددها الكلي (بنعرض آخر 50 بس)
    public ReservationStatus? Status { get; set; }                                               // الفلتر الحالي
}