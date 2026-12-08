using Microsoft.Extensions.Caching.Memory;               // عشان IMemoryCache
using Restaurant.Application.Common;                     // عشان Result
using Restaurant.Application.DTOs;                       // عشان CategoryDto
using Restaurant.Application.Interfaces.Services;        // عشان ICategoryService

namespace Restaurant.Application.Services.Caching; // مساحة اسم خدمات الكاش

public class CachedCategoryService : ICategoryService // نفس فكرة الـ Decorator
{
    private readonly ICategoryService _inner;             // الخدمة الحقيقية
    private readonly IMemoryCache _cache;                 // الكاش
    private readonly MenuCacheInvalidator _invalidator;   // نفس الـ Invalidator بتاع المنيو، لأن عدد الأصناف في كل تصنيف بيتغير لما المنيو يتعدّل

    public CachedCategoryService(ICategoryService inner, IMemoryCache cache, MenuCacheInvalidator invalidator)
    {
        _inner = inner;
        _cache = cache;
        _invalidator = invalidator;
    }

    // قايمة التصنيفات بتتطلب في الصفحة الرئيسية وصفحة المنيو وفورم الأدمن، وبتتغير نادراً
    public async Task<IReadOnlyList<CategoryDto>> GetAllAsync()
    {
        var cached = await _cache.GetOrCreateAsync("menu:categories", entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5); // مدة أطول، والتعديل بيمسحها فوراً على أي حال
            entry.AddExpirationToken(_invalidator.GetToken());
            return _inner.GetAllAsync();
        });

        return cached!;
    }

    public Task<CategoryDto> GetByIdAsync(int id) => _inner.GetByIdAsync(id); // بدون كاش

    public async Task<Result<int>> CreateAsync(CategoryDto dto)
    {
        var result = await _inner.CreateAsync(dto);
        if (result.IsSuccess) _invalidator.Invalidate();
        return result;
    }

    public async Task<Result> UpdateAsync(CategoryDto dto)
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