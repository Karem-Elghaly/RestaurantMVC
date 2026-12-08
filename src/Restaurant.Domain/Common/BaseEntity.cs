namespace Restaurant.Domain.Common; // مساحة الاسم: بتنظم الكلاسات وتمنع تضارب الأسماء

// abstract = كلاس أب مينفعش نعمل منه Object مباشرة، بس الكلاسات التانية ترث منه
public abstract class BaseEntity
{
    public int Id { get; set; } // المفتاح الأساسي (Primary Key)، EF Core بيخليه Identity تلقائي

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow; // وقت الإنشاء بتوقيت UTC عشان يبقى موحد

    public DateTime? UpdatedAt { get; set; } // وقت آخر تعديل، الـ ? معناها ممكن يكون null لو مفيش تعديل

    public bool IsDeleted { get; set; } // Soft Delete: بنعلّم السجل إنه محذوف بدل ما نمسحه فعلياً
}