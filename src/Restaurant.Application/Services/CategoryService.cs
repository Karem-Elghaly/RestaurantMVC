using System.Linq.Expressions;                         // عشان Expression<Func<...>>
using Microsoft.EntityFrameworkCore;                   // عشان ToListAsync وAsNoTracking
using Restaurant.Application.Common;                   // عشان Result وNotFoundException
using Restaurant.Application.DTOs;                     // عشان CategoryDto
using Restaurant.Application.Interfaces.Repositories;  // عشان IUnitOfWork
using Restaurant.Application.Interfaces.Services;      // عشان ICategoryService
using Restaurant.Application.Mappings;                 // عشان ToEntity وUpdateEntity
using Restaurant.Domain.Entities;                      // عشان Category

namespace Restaurant.Application.Services; // مساحة اسم الـ Services

public class CategoryService : ICategoryService // بينفذ العقد اللي كتبناه
{
    private readonly IUnitOfWork _uow; // الـ Unit of Work بييجي من الـ DI

    public CategoryService(IUnitOfWork uow) => _uow = uow; // الـ Constructor Injection

    // Projection: بنحول Category لـ CategoryDto جوه الـ SQL، وبنحسب عدد الأصناف بـ Count
    private static readonly Expression<Func<Category, CategoryDto>> ToDto = c => new CategoryDto
    {
        Id = c.Id,                       // الرقم
        Name = c.Name,                   // الاسم
        Description = c.Description,     // الوصف
        ImageUrl = c.ImageUrl,           // الصورة
        DisplayOrder = c.DisplayOrder,   // الترتيب
        ItemsCount = c.MenuItems.Count() // عدد الأصناف (الـ Query Filter بيستبعد المحذوف)
    };

    public async Task<IReadOnlyList<CategoryDto>> GetAllAsync()
        => await _uow.Categories.Query()
            .AsNoTracking()                  // قراءة فقط، فمش محتاجين تتبع التغييرات (أسرع)
            .OrderBy(c => c.DisplayOrder)    // الأول بالترتيب
            .ThenBy(c => c.Name)             // وبعدين بالاسم
            .Select(ToDto)                   // نحوّل لـ DTO في الـ SQL
            .ToListAsync();                  // نفّذ الاستعلام

    public async Task<CategoryDto> GetByIdAsync(int id)
    {
        var category = await _uow.Categories.Query()
            .AsNoTracking()
            .Where(c => c.Id == id)          // نفلتر بالـ Id
            .Select(ToDto)
            .FirstOrDefaultAsync();          // أول نتيجة أو null

        return category ?? throw new NotFoundException(nameof(Category), id); // لو null نرمي NotFoundException
    }

    public async Task<Result<int>> CreateAsync(CategoryDto dto)
    {
        var name = dto.Name.Trim(); // نشيل المسافات الزيادة

        if (await _uow.Categories.AnyAsync(c => c.Name == name)) // الاسم متكرر؟ (SQL Server مش حساس لحالة الحروف)
            return Result<int>.Failure("A category with this name already exists.");

        var entity = dto.ToEntity(); // نحوّل الـ DTO لـ Entity بـ Mapperly
        entity.Name = name;          // نحط الاسم بعد الـ Trim

        await _uow.Categories.AddAsync(entity); // نضيفه (لسه مش اتحفظ)
        await _uow.SaveChangesAsync();          // نحفظ، وهنا الـ Id بيتولد

        return Result<int>.Success(entity.Id);  // نرجع الـ Id الجديد
    }

    public async Task<Result> UpdateAsync(CategoryDto dto)
    {
        var entity = await _uow.Categories.GetByIdAsync(dto.Id); // نجيب التصنيف الحالي
        if (entity is null) return Result.Failure("Category not found.");

        var name = dto.Name.Trim();

        // نفس فحص التكرار بس بنستبعد التصنيف نفسه (c.Id != dto.Id) عشان يقدر يحفظ من غير ما يغير الاسم
        if (await _uow.Categories.AnyAsync(c => c.Name == name && c.Id != dto.Id))
            return Result.Failure("A category with this name already exists.");

        dto.UpdateEntity(entity); // ننقل القيم الجديدة على الـ Entity الموجود
        entity.Name = name;       // الاسم بعد الـ Trim

        _uow.Categories.Update(entity); // نعلّمه إنه اتعدّل
        await _uow.SaveChangesAsync();  // نحفظ

        return Result.Success();
    }

    public async Task<Result> DeleteAsync(int id)
    {
        var entity = await _uow.Categories.GetByIdAsync(id);
        if (entity is null) return Result.Failure("Category not found.");

        // منحذفش تصنيف لسه فيه أصناف (وده كمان محمي في الداتابيز بـ DeleteBehavior.Restrict)
        if (await _uow.MenuItems.AnyAsync(m => m.CategoryId == id))
            return Result.Failure("Cannot delete a category that still contains menu items.");

        _uow.Categories.Remove(entity); // Soft Delete
        await _uow.SaveChangesAsync();

        return Result.Success();
    }
}