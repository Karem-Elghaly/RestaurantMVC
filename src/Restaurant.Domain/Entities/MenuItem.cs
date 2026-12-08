using Restaurant.Domain.Common; // عشان BaseEntity

namespace Restaurant.Domain.Entities; // مساحة اسم الـ Entities

public class MenuItem : BaseEntity // صنف أكل في المنيو
{
    public string Name { get; set; } = string.Empty; // اسم الصنف

    public string Description { get; set; } = string.Empty; // وصف الصنف

    public string? Ingredients { get; set; } // المكونات (اختياري)

    public decimal Price { get; set; } // السعر، decimal هو النوع الصح للفلوس (مش double)

    public string? ImageUrl { get; set; } // مسار صورة الصنف

    public bool IsAvailable { get; set; } = true; // متاح للطلب ولا لأ، الافتراضي متاح

    public int CategoryId { get; set; } // المفتاح الأجنبي (Foreign Key) للتصنيف

    public Category Category { get; set; } = null!; // Navigation Property، null! يعني EF هيملاها

    public ICollection<Review> Reviews { get; set; } = new List<Review>(); // تقييمات الصنف

    public ICollection<Favorite> Favorites { get; set; } = new List<Favorite>(); // اللي ضافوه للمفضلة
}