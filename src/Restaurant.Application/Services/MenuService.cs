using Microsoft.EntityFrameworkCore;                   // عشان ToListAsync وCountAsync وAsNoTracking
using Restaurant.Application.Common;                  // عشان Result وPagedList وNotFoundException
using Restaurant.Application.DTOs;                     // عشان الـ DTOs
using Restaurant.Application.Interfaces.Repositories;  // عشان IUnitOfWork
using Restaurant.Application.Interfaces.Services;      // عشان IMenuService
using Restaurant.Application.Mappings;                 // عشان ApplicationMapper وMenuItemProjections
using Restaurant.Domain.Entities;                      // عشان MenuItem

namespace Restaurant.Application.Services; // مساحة اسم الـ Services

public class MenuService : IMenuService // بينفذ عقد المنيو
{
    private readonly IUnitOfWork _uow; // الـ Unit of Work

    public MenuService(IUnitOfWork uow) => _uow = uow; // الـ Constructor Injection

    public async Task<PagedList<MenuItemDto>> GetMenuAsync(
        string? search, int? categoryId, string? sortBy, int pageNumber, int pageSize, string? userId = null)
    {
        pageNumber = Math.Max(1, pageNumber);  // رقم الصفحة مينزلش عن 1
        pageSize = Math.Clamp(pageSize, 1, 50); // حجم الصفحة بين 1 و50 (حماية من طلب 100000 صنف مرة واحدة)

        var query = _uow.MenuItems.Query().AsNoTracking(); // نبدأ بالاستعلام الأساسي للقراءة فقط

        if (!string.IsNullOrWhiteSpace(search)) // لو في نص بحث
        {
            var term = search.Trim(); // نشيل المسافات
            query = query.Where(m => m.Name.Contains(term) || m.Description.Contains(term)); // بيتترجم لـ LIKE '%term%'
        }

        if (categoryId.HasValue) // لو في فلتر تصنيف
            query = query.Where(m => m.CategoryId == categoryId.Value);

        // الترتيب حسب اختيار المستخدم، والافتراضي بترتيب التصنيف ثم الاسم
        var ordered = sortBy switch
        {
            "price_asc" => query.OrderBy(m => m.Price),                  // الأرخص أول
            "price_desc" => query.OrderByDescending(m => m.Price),       // الأغلى أول
            "rating" => query.OrderByDescending(m => m.Reviews.Average(r => (double?)r.Rating)), // الأعلى تقييم أول
            "newest" => query.OrderByDescending(m => m.CreatedAt),       // الأحدث أول
            _ => query.OrderBy(m => m.Category.DisplayOrder).ThenBy(m => m.Name) // الافتراضي
        };

        var totalCount = await query.CountAsync(); // العدد الكلي بعد الفلترة (للترقيم)

        var items = await ordered
            .ThenBy(m => m.Id)                          // ترتيب ثانوي ثابت، وإلا الصفحات ممكن تكرر عناصر لما التقييمات تتساوى
            .Skip((pageNumber - 1) * pageSize)          // نتخطى صفحات قبل الحالية
            .Take(pageSize)                             // نجيب عناصر الصفحة دي بس
            .Select(MenuItemProjections.ToDto(userId))  // نحوّل لـ DTO جوه الـ SQL
            .ToListAsync();                             // نفّذ

        return new PagedList<MenuItemDto>(items, totalCount, pageNumber, pageSize);
    }

    public async Task<MenuItemDto> GetByIdAsync(int id, string? userId = null)
    {
        var item = await _uow.MenuItems.Query()
            .AsNoTracking()
            .Where(m => m.Id == id)
            .Select(MenuItemProjections.ToDto(userId))
            .FirstOrDefaultAsync();

        return item ?? throw new NotFoundException(nameof(MenuItem), id); // لو مش موجود نرمي 404
    }

    public async Task<IReadOnlyList<MenuItemDto>> GetPopularAsync(int count)
        => await _uow.MenuItems.Query()
            .AsNoTracking()
            .Where(m => m.IsAvailable)                                                // المتاح بس
            .OrderByDescending(m => m.Reviews.Average(r => (double?)r.Rating))        // الأعلى تقييم
            .ThenByDescending(m => m.Reviews.Count())                                 // ولو اتساووا، الأكتر تقييمات
            .ThenBy(m => m.Id)                                                        // ترتيب ثابت
            .Take(Math.Clamp(count, 1, 20))                                           // حد أقصى 20
            .Select(MenuItemProjections.ToDto(null))                                  // مفيش مستخدم هنا فمفيش مفضلة
            .ToListAsync();

    public async Task<CreateMenuItemDto> GetForEditAsync(int id)
    {
        var entity = await _uow.MenuItems.GetByIdAsync(id); // نجيب الـ Entity
        if (entity is null) throw new NotFoundException(nameof(MenuItem), id);

        return entity.ToEditDto(); // نحوله لـ DTO الفورم بـ Mapperly
    }

    public async Task<Result<int>> CreateAsync(CreateMenuItemDto dto)
    {
        if (!await _uow.Categories.AnyAsync(c => c.Id == dto.CategoryId)) // التصنيف لازم يكون موجود
            return Result<int>.Failure("Selected category does not exist.");

        var entity = dto.ToEntity(); // DTO لـ Entity
        entity.Name = dto.Name.Trim(); // نشيل المسافات من الاسم

        await _uow.MenuItems.AddAsync(entity);
        await _uow.SaveChangesAsync();

        return Result<int>.Success(entity.Id);
    }

    public async Task<Result> UpdateAsync(CreateMenuItemDto dto)
    {
        var entity = await _uow.MenuItems.GetByIdAsync(dto.Id);
        if (entity is null) return Result.Failure("Menu item not found.");

        if (!await _uow.Categories.AnyAsync(c => c.Id == dto.CategoryId))
            return Result.Failure("Selected category does not exist.");


        dto.UpdateEntity(entity);       // ننقل القيم الجديدة على الـ Entity
        entity.Name = dto.Name.Trim();
        _uow.MenuItems.Update(entity);
        await _uow.SaveChangesAsync();

        return Result.Success();
    }

    public async Task<Result> DeleteAsync(int id)
    {
        var entity = await _uow.MenuItems.GetByIdAsync(id);
        if (entity is null) return Result.Failure("Menu item not found.");

        _uow.MenuItems.Remove(entity); // Soft Delete، فالطلبات القديمة اللي فيها الصنف ده متتأثرش
        await _uow.SaveChangesAsync();

        return Result.Success();
    }
}