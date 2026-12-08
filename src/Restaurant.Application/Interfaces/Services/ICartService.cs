using Restaurant.Application.Common; // عشان Result
using Restaurant.Application.DTOs;   // عشان CartDto

namespace Restaurant.Application.Interfaces.Services; // مساحة اسم عقود الـ Services

// ملحوظة: الـ userId ممكن يكون معرف مستخدم مسجل أو معرف جلسة الضيف (Session Id)
public interface ICartService // عقد التعامل مع السلة
{
    Task<CartDto> GetCartAsync(string userId); // جيب السلة (وتنشئها لو مش موجودة)

    Task<Result<CartDto>> AddItemAsync(string userId, int menuItemId, int quantity); // أضف صنف، وبيرجع السلة المحدثة

    Task<Result<CartDto>> UpdateQuantityAsync(string userId, int cartItemId, int quantity); // غيّر كمية سطر

    Task<Result<CartDto>> RemoveItemAsync(string userId, int cartItemId); // احذف سطر

    Task<Result> ClearAsync(string userId); // فضّي السلة

    Task<int> GetItemsCountAsync(string userId); // عدد القطع للأيقونة في الـ Navbar

    Task MergeGuestCartAsync(string guestId, string userId); // ادمج سلة الضيف في سلة المستخدم بعد الـ Login
}