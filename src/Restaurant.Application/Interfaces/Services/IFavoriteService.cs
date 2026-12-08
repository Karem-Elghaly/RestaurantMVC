using Restaurant.Application.Common; // عشان Result
using Restaurant.Application.DTOs;   // عشان MenuItemDto

namespace Restaurant.Application.Interfaces.Services; // مساحة اسم عقود الـ Services

public interface IFavoriteService // عقد التعامل مع المفضلة
{
    Task<Result<bool>> ToggleAsync(string userId, int menuItemId); // لو مفضل يشيله ولو مش مفضل يضيفه، وبيرجع true لو بقى مفضل

    Task<IReadOnlyList<MenuItemDto>> GetUserFavoritesAsync(string userId); // أصناف المفضلة لمستخدم
}