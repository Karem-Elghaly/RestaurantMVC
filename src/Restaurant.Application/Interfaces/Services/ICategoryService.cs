using Restaurant.Application.Common; // عشان Result
using Restaurant.Application.DTOs;   // عشان CategoryDto

namespace Restaurant.Application.Interfaces.Services; // مساحة اسم عقود الـ Services

public interface ICategoryService // عقد التعامل مع التصنيفات
{
    Task<IReadOnlyList<CategoryDto>> GetAllAsync(); // كل التصنيفات مرتبة بـ DisplayOrder

    Task<CategoryDto> GetByIdAsync(int id); // تصنيف واحد، وبترمي NotFoundException لو مش موجود

    Task<Result<int>> CreateAsync(CategoryDto dto); // إضافة تصنيف

    Task<Result> UpdateAsync(CategoryDto dto); // تعديل تصنيف

    Task<Result> DeleteAsync(int id); // حذف تصنيف (بيفشل لو فيه أصناف تحته)
}