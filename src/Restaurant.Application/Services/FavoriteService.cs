using Microsoft.EntityFrameworkCore;                   // عشان ToListAsync وDbUpdateException
using Restaurant.Application.Common;                   // عشان Result
using Restaurant.Application.DTOs;                     // عشان MenuItemDto
using Restaurant.Application.Interfaces.Repositories;  // عشان IUnitOfWork
using Restaurant.Application.Interfaces.Services;      // عشان IFavoriteService
using Restaurant.Application.Mappings;                 // عشان MenuItemProjections
using Restaurant.Domain.Entities;                      // عشان Favorite

namespace Restaurant.Application.Services; // مساحة اسم الـ Services

public class FavoriteService : IFavoriteService // بينفذ عقد المفضلة
{
    private readonly IUnitOfWork _uow; // الـ Unit of Work

    public FavoriteService(IUnitOfWork uow) => _uow = uow; // الـ Constructor Injection

    public async Task<Result<bool>> ToggleAsync(string userId, int menuItemId)
    {
        var existing = await _uow.Favorites.FirstOrDefaultAsync(f => f.UserId == userId && f.MenuItemId == menuItemId);

        if (existing is not null) // موجود في المفضلة، يبقى المستخدم عايز يشيله
        {
            _uow.Favorites.Remove(existing); // Soft Delete
            await _uow.SaveChangesAsync();
            return Result<bool>.Success(false); // false = بقى مش مفضل
        }

        if (!await _uow.MenuItems.AnyAsync(m => m.Id == menuItemId)) // نتأكد إن الصنف موجود قبل ما نضيفه
            return Result<bool>.Failure("Menu item not found.");

        await _uow.Favorites.AddAsync(new Favorite { UserId = userId, MenuItemId = menuItemId });

        try
        {
            await _uow.SaveChangesAsync();
        }
        catch (DbUpdateException) // ضغطتين متزامنتين: التانية هتتحفظ بالفعل، فالنتيجة النهائية "مفضل"
        {
            // مفيش حاجة نعملها، الـ Unique Index منع التكرار
        }

        return Result<bool>.Success(true); // true = بقى مفضل
    }

    public async Task<IReadOnlyList<MenuItemDto>> GetUserFavoritesAsync(string userId)
        => await _uow.Favorites.Query()
            .AsNoTracking()
            .Where(f => f.UserId == userId)
            .OrderByDescending(f => f.CreatedAt)           // آخر المضاف أول
            .Select(f => f.MenuItem)                       // نجيب الصنف نفسه
            .Select(MenuItemProjections.ToDto(userId))     // ونحوله لـ DTO (IsFavorite هتطلع true تلقائي)
            .ToListAsync();
}