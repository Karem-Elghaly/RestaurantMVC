namespace Restaurant.Application.DTOs; // مساحة اسم الـ DTOs

public class ReviewDto // التقييم للعرض
{
    public int Id { get; set; } // رقم التقييم

    public string UserName { get; set; } = string.Empty; // اسم صاحب التقييم

    public int Rating { get; set; } // النجوم من 1 لـ 5

    public string? Comment { get; set; } // التعليق

    public DateTime CreatedAt { get; set; } // وقت التقييم
}