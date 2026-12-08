using Microsoft.EntityFrameworkCore;                   // عشان ToListAsync وDbUpdateException
using Restaurant.Application.Common;                   // عشان Result
using Restaurant.Application.DTOs;                     // عشان الـ DTOs
using Restaurant.Application.Interfaces.Repositories;  // عشان IUnitOfWork
using Restaurant.Application.Interfaces.Services;      // عشان IReviewService
using Restaurant.Application.Mappings;                 // عشان ProjectToDto
using Restaurant.Domain.Entities;                      // عشان Review
using Restaurant.Domain.Enums;                         // عشان OrderStatus

namespace Restaurant.Application.Services; // مساحة اسم الـ Services

public class ReviewService : IReviewService // بينفذ عقد التقييمات
{
    private readonly IUnitOfWork _uow; // الـ Unit of Work

    public ReviewService(IUnitOfWork uow) => _uow = uow; // الـ Constructor Injection

    // العميل مسموحله يقيّم بس لو استلم الصنف فعلاً (طلب Delivered فيه الصنف ده)
    private Task<bool> HasReceivedItemAsync(string userId, int menuItemId)
        => _uow.OrderItems.AnyAsync(oi =>
            oi.MenuItemId == menuItemId
            && oi.Order.UserId == userId
            && oi.Order.Status == OrderStatus.Delivered);

    public async Task<bool> CanReviewAsync(string userId, int menuItemId)
    {
        if (!await HasReceivedItemAsync(userId, menuItemId)) return false; // مستلمهوش

        // ومقيّمهوش قبل كده
        return !await _uow.Reviews.AnyAsync(r => r.UserId == userId && r.MenuItemId == menuItemId);
    }

    public async Task<Result> AddAsync(string userId, string userName, CreateReviewDto dto)
    {
        if (!await _uow.MenuItems.AnyAsync(m => m.Id == dto.MenuItemId)) // الصنف موجود؟
            return Result.Failure("Menu item not found.");

        if (!await HasReceivedItemAsync(userId, dto.MenuItemId))
            return Result.Failure("You can only review items from your delivered orders.");

        if (await _uow.Reviews.AnyAsync(r => r.UserId == userId && r.MenuItemId == dto.MenuItemId))
            return Result.Failure("You have already reviewed this item.");

        await _uow.Reviews.AddAsync(new Review
        {
            UserId = userId,                       // صاحب التقييم
            UserName = userName,                   // اسمه (Snapshot)
            MenuItemId = dto.MenuItemId,           // الصنف
            Rating = dto.Rating,                   // النجوم
            Comment = dto.Comment?.Trim()          // التعليق
        });

        try
        {
            await _uow.SaveChangesAsync(); // نحفظ
        }
        catch (DbUpdateException) // لو ضغطتين متزامنتين عدّوا الفحص، الـ Unique Index في الداتابيز بيرفض التاني
        {
            return Result.Failure("You have already reviewed this item.");
        }

        return Result.Success();
    }

    public async Task<IReadOnlyList<ReviewDto>> GetByMenuItemAsync(int menuItemId)
        => await _uow.Reviews.Query()
            .AsNoTracking()
            .Where(r => r.MenuItemId == menuItemId)
            .OrderByDescending(r => r.CreatedAt) // الأحدث أول
            .ProjectToDto()
            .ToListAsync();

    public async Task<Result> DeleteAsync(int reviewId)
    {
        var review = await _uow.Reviews.GetByIdAsync(reviewId);
        if (review is null) return Result.Failure("Review not found.");

        _uow.Reviews.Remove(review); // Soft Delete، وبعدها يقدر العميل يقيّم تاني بفضل الـ Filtered Index
        await _uow.SaveChangesAsync();
        return Result.Success();
    }
}