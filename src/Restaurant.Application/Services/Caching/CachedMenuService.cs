using Microsoft.Extensions.Caching.Memory;               // عشان IMemoryCache وGetOrCreateAsync
using Restaurant.Application.Common;                     // عشان Result وPagedList
using Restaurant.Application.DTOs;                       // عشان الـ DTOs
using Restaurant.Application.Interfaces.Services;        // عشان IMenuService

namespace Restaurant.Application.Services.Caching; // مساحة اسم خدمات الكاش

public class CachedMenuService : IMenuService // بينفذ نفس العقد، فباقي الكود مش بيحس إن في كاش
{
    private readonly IMenuService _inner;                 // الخدمة الحقيقية اللي بنلفّها
    private readonly IMemoryCache _cache;                 // الكاش في الذاكرة
    private readonly MenuCacheInvalidator _invalidator;   // اللي بيمسح الكاش

    public CachedMenuService(IMenuService inner, IMemoryCache cache, MenuCacheInvalidator invalidator)
    {
        _inner = inner;               // نخزن الخدمة الحقيقية
        _cache = cache;               // ونخزن الكاش
        _invalidator = invalidator;   // ونخزن الـ Invalidator
    }

    // مش بنكاشها: النتيجة بتتغير بحسب البحث والفلتر والصفحة والمستخدم (المفضلة)، فهتبقى مفاتيح كتير بفايدة قليلة
    public Task<PagedList<MenuItemDto>> GetMenuAsync(
        string? search, int? categoryId, string? sortBy, int pageNumber, int pageSize, string? userId = null)
        => _inner.GetMenuAsync(search, categoryId, sortBy, pageNumber, pageSize, userId);

    // نفس السبب: فيها حالة المفضلة الخاصة بالمستخدم
    public Task<MenuItemDto> GetByIdAsync(int id, string? userId = null) => _inner.GetByIdAsync(id, userId);

    // دي اللي بتتحمل في كل زيارة للصفحة الرئيسية وبتفضل ثابتة بين الزوار، فهي أنسب حاجة للكاش
    public async Task<IReadOnlyList<MenuItemDto>> GetPopularAsync(int count)
    {
        var size = Math.Clamp(count, 1, 20); // نفس حدود الخدمة الأصلية، عشان مفتاح الكاش يتطابق مع اللي بيتنفذ فعلاً

        var cached = await _cache.GetOrCreateAsync($"menu:popular:{size}", entry => // لو مش في الكاش بنشغّل الدالة ونخزن الناتج
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(2); // التقييمات بتتغير من غير ما نعدّل المنيو، فمدة قصيرة
            entry.AddExpirationToken(_invalidator.GetToken());                // ويتمسح فوراً لو الأدمن عدّل المنيو
            return _inner.GetPopularAsync(size);
        });

        return cached!; // الدالة مبترجعش null
    }

    public Task<CreateMenuItemDto> GetForEditAsync(int id) => _inner.GetForEditAsync(id); // الأدمن لازم يشوف أحدث بيانات، فمفيش كاش

    public async Task<Result<int>> CreateAsync(CreateMenuItemDto dto)
    {
        var result = await _inner.CreateAsync(dto);           // ننفذ الأول
        if (result.IsSuccess) _invalidator.Invalidate();      // ولو نجح نمسح الكاش (بعد الحفظ مش قبله)
        return result;
    }

    public async Task<Result> UpdateAsync(CreateMenuItemDto dto)
    {
        var result = await _inner.UpdateAsync(dto);
        if (result.IsSuccess) _invalidator.Invalidate();
        return result;
    }

    public async Task<Result> DeleteAsync(int id)
    {
        var result = await _inner.DeleteAsync(id);
        if (result.IsSuccess) _invalidator.Invalidate();
        return result;
    }
}