namespace Restaurant.Application.DTOs; // مساحة اسم الـ DTOs

public class CreateReviewDto // بيانات تقييم جديد
{
    public int MenuItemId { get; set; } // الصنف المقيَّم

    public int Rating { get; set; } // النجوم من 1 لـ 5

    public string? Comment { get; set; } // التعليق (اختياري)
}