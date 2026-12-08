using Restaurant.Domain.Common; // عشان BaseEntity

namespace Restaurant.Domain.Entities; // مساحة اسم الـ Entities

public class Table : BaseEntity // طاولة في المطعم
{
    public int Number { get; set; } // رقم الطاولة

    public int Capacity { get; set; } // عدد الأشخاص اللي بتساعهم

    public bool IsActive { get; set; } = true; // هل الطاولة متاحة للحجز

    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>(); // الحجوزات على الطاولة
}