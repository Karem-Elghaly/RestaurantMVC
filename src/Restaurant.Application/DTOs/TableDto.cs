namespace Restaurant.Application.DTOs; // مساحة اسم الـ DTOs

public class TableDto // بيانات الطاولة لشاشة الأدمن
{
    public int Id { get; set; } // 0 = إضافة جديدة

    public int Number { get; set; } // رقم الطاولة

    public int Capacity { get; set; } // السعة

    public bool IsActive { get; set; } = true; // متاحة للحجز؟
}