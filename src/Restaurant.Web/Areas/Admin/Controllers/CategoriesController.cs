using FluentValidation;                              // عشان IValidator
using Microsoft.AspNetCore.Authorization;            // عشان [Authorize]
using Microsoft.AspNetCore.Mvc;                      // عشان IActionResult
using Restaurant.Application.DTOs;                   // عشان CategoryDto
using Restaurant.Application.Interfaces.Services;    // عشان ICategoryService
using Restaurant.Web.Extensions;                     // عشان AddToModelState

namespace Restaurant.Web.Areas.Admin.Controllers; // مساحة اسم الـ Controllers بتاعة الأدمن

[Authorize(Roles = AdminRoles.AdminOnly)] // للأدمن بس
public class CategoriesController : AdminControllerBase
{
    private readonly ICategoryService _categoryService;      // خدمة التصنيفات
    private readonly IValidator<CategoryDto> _validator;     // قواعد الفورم

    public CategoriesController(ICategoryService categoryService, IValidator<CategoryDto> validator)
    {
        _categoryService = categoryService;
        _validator = validator;
    }

    // GET: /Admin/Categories
    public async Task<IActionResult> Index() => View(await _categoryService.GetAllAsync());

    // GET: /Admin/Categories/Create
    [HttpGet]
    public IActionResult Create() => View("Form", new CategoryDto { DisplayOrder = 0 });

    // POST: /Admin/Categories/Create
    [HttpPost]
    public async Task<IActionResult> Create(CategoryDto dto)
    {
        dto.Id = 0;          // إضافة جديدة
        dto.ImageUrl = null; // مفيش رفع صور للتصنيفات حالياً

        var validation = await _validator.ValidateAsync(dto);
        if (!validation.IsValid)
        {
            validation.AddToModelState(ModelState);
            return View("Form", dto);
        }

        var result = await _categoryService.CreateAsync(dto);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(nameof(CategoryDto.Name), result.Error!); // الخطأ الوحيد المتوقع: الاسم متكرر
            return View("Form", dto);
        }

        TempData["Success"] = $"'{dto.Name}' was added.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Admin/Categories/Edit/3
    [HttpGet]
    public async Task<IActionResult> Edit(int id) => View("Form", await _categoryService.GetByIdAsync(id));

    // POST: /Admin/Categories/Edit/3
    [HttpPost]
    public async Task<IActionResult> Edit(int id, CategoryDto dto)
    {
        var existing = await _categoryService.GetByIdAsync(id); // بيتأكد إنه موجود وبيجيب الحالة الحقيقية

        dto.Id = id;                      // الـ Id من الرابط
        dto.ImageUrl = existing.ImageUrl; // مبنثقش في الصورة الجاية من الفورم

        var validation = await _validator.ValidateAsync(dto);
        if (!validation.IsValid)
        {
            validation.AddToModelState(ModelState);
            return View("Form", dto);
        }

        var result = await _categoryService.UpdateAsync(dto);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(nameof(CategoryDto.Name), result.Error!);
            return View("Form", dto);
        }

        TempData["Success"] = $"'{dto.Name}' was updated.";
        return RedirectToAction(nameof(Index));
    }

    // POST: /Admin/Categories/Delete
    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _categoryService.DeleteAsync(id); // بتفشل لو فيه أصناف تحت التصنيف

        TempData[result.IsSuccess ? "Success" : "Error"] = result.IsSuccess ? "The course was removed." : result.Error;
        return RedirectToAction(nameof(Index));
    }
}