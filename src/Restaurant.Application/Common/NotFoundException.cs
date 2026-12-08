namespace Restaurant.Application.Common; // مساحة اسم الأدوات المشتركة

// Exception مخصص بنرميه لما كيان مش موجود، والـ Middleware هيحوله لصفحة 404
public class NotFoundException : Exception
{
    // بنبني رسالة واضحة من اسم الكيان والمفتاح، وبنمررها للـ base (كلاس Exception الأب)
    public NotFoundException(string entityName, object key)
        : base($"{entityName} with id '{key}' was not found.") // مثال: "MenuItem with id '5' was not found."
    {
    }
}