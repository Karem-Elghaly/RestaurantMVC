
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using Restaurant.Application.DTOs;
using Restaurant.Application.Interfaces.Services;
using Restaurant.Web.Extensions;
using Restaurant.Web.Services;
using Restaurant.Web.ViewModels.Admin;

namespace Restaurant.Web.Areas.Admin.Controllers;

[Authorize(Roles = AdminRoles.AdminOnly)]
public class MenuItemsController : AdminControllerBase
{
    private const int PageSize = 12;

    private readonly IMenuService _menuService;
    private readonly ICategoryService _categoryService;
    private readonly IValidator<CreateMenuItemDto> _validator;
    private readonly ImageStorage _images;

    public MenuItemsController(
        IMenuService menuService,
        ICategoryService categoryService,
        IValidator<CreateMenuItemDto> validator,
        ImageStorage images)
    {
        _menuService = menuService;
        _categoryService = categoryService;
        _validator = validator;
        _images = images;
    }

    // الرجوع لنفس الصفحة بشرط أن الرابط محلي
    private IActionResult RedirectBack(string? returnUrl)
        => !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction(nameof(Index));

    // تجهيز الفورم وقائمة التصنيفات
    private async Task<IActionResult> ShowFormAsync(
        MenuItemFormViewModel vm,
        string? currentImageUrl)
    {
        vm.Categories = await _categoryService.GetAllAsync();
        vm.CurrentImageUrl = currentImageUrl;

        return View("Form", vm);
    }

    // حفظ الصورة المرفوعة
    private async Task<string?> TryStoreImageAsync(IFormFile? file)
    {
        if (file is null || file.Length == 0)
            return null;

        var saved = await _images.SaveAsync(file);

        if (!saved.IsSuccess)
        {
            ModelState.AddModelError("Image", saved.Error!);
            return null;
        }

        return saved.Data;
    }

    // GET: /Admin/MenuItems
    [HttpGet]
    public async Task<IActionResult> Index(
        string? q,
        int? categoryId,
        int page = 1)
    {
        q = string.IsNullOrWhiteSpace(q) ? null : q.Trim();
        page = Math.Max(1, page);

        var items = await _menuService.GetMenuAsync(
            q,
            categoryId,
            null,
            page,
            PageSize);

        if (items.TotalPages > 0 && page > items.TotalPages)
        {
            return RedirectToAction(
                nameof(Index),
                new
                {
                    q,
                    categoryId,
                    page = items.TotalPages
                });
        }

        return View(new MenuItemsIndexViewModel
        {
            Items = items,
            Categories = await _categoryService.GetAllAsync(),
            Search = q,
            CategoryId = categoryId
        });
    }

    // GET: /Admin/MenuItems/Create
    [HttpGet]
    public Task<IActionResult> Create()
        => ShowFormAsync(
            new MenuItemFormViewModel
            {
                Form = new CreateMenuItemDto
                {
                    IsAvailable = true
                }
            },
            null);

    // POST: /Admin/MenuItems/Create
    [HttpPost]
    [RequestSizeLimit(3 * 1024 * 1024)] // الحد الأقصى لحجم الطلب 3 ميجابايت
    public async Task<IActionResult> Create(MenuItemFormViewModel vm)
    {
        var form = vm.Form;

        form.Id = 0;
        form.ImageUrl = null;

        var validation = await _validator.ValidateAsync(form);

        if (!validation.IsValid)
        {
            validation.AddToModelState(ModelState, "Form");

            return await ShowFormAsync(vm, null);
        }

        var newImage = await TryStoreImageAsync(vm.Image);

        if (!ModelState.IsValid)
            return await ShowFormAsync(vm, null);

        form.ImageUrl = newImage;

        var result = await _menuService.CreateAsync(form);

        if (!result.IsSuccess)
        {
            _images.Delete(newImage);

            ModelState.AddModelError(
                string.Empty,
                result.Error!);

            return await ShowFormAsync(vm, null);
        }

        TempData["Success"] =
            $"'{form.Name}' was added to the menu.";

        return RedirectToAction(nameof(Index));
    }

    // GET: /Admin/MenuItems/Edit/5
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var dto = await _menuService.GetForEditAsync(id);

        return await ShowFormAsync(
            new MenuItemFormViewModel
            {
                Form = dto
            },
            dto.ImageUrl);
    }

    // POST: /Admin/MenuItems/Edit/5
    [HttpPost]
    [RequestSizeLimit(3 * 1024 * 1024)] // الحد الأقصى لحجم الطلب 3 ميجابايت
    public async Task<IActionResult> Edit(
        int id,
        MenuItemFormViewModel vm)
    {
        var existing = await _menuService.GetForEditAsync(id);

        var form = vm.Form;

        // الاعتماد على البيانات الحقيقية من قاعدة البيانات
        form.Id = id;
        form.ImageUrl = existing.ImageUrl;

        var validation = await _validator.ValidateAsync(form);

        if (!validation.IsValid)
        {
            validation.AddToModelState(ModelState, "Form");

            return await ShowFormAsync(
                vm,
                existing.ImageUrl);
        }

        var newImage = await TryStoreImageAsync(vm.Image);

        if (!ModelState.IsValid)
        {
            return await ShowFormAsync(
                vm,
                existing.ImageUrl);
        }

        // صورة جديدة أو حذف الصورة الحالية
        if (newImage is not null)
        {
            form.ImageUrl = newImage;
        }
        else if (vm.RemoveImage)
        {
            form.ImageUrl = null;
        }

        var result = await _menuService.UpdateAsync(form);

        if (!result.IsSuccess)
        {
            _images.Delete(newImage);

            ModelState.AddModelError(
                string.Empty,
                result.Error!);

            return await ShowFormAsync(
                vm,
                existing.ImageUrl);
        }

        // حذف الصورة القديمة بعد نجاح التعديل فقط
        if (form.ImageUrl != existing.ImageUrl)
        {
            _images.Delete(existing.ImageUrl);
        }

        TempData["Success"] =
            $"'{form.Name}' was updated.";

        return RedirectToAction(nameof(Index));
    }

    // POST: إتاحة أو إيقاف صنف
    [HttpPost]
    public async Task<IActionResult> ToggleAvailability(
        int id,
        string? returnUrl)
    {
        var dto = await _menuService.GetForEditAsync(id);

        dto.IsAvailable = !dto.IsAvailable;

        var result = await _menuService.UpdateAsync(dto);

        TempData[result.IsSuccess ? "Success" : "Error"] =
            result.IsSuccess
                ? $"'{dto.Name}' is now {(dto.IsAvailable ? "available" : "unavailable")}."
                : result.Error;

        return RedirectBack(returnUrl);
    }

    // POST: حذف صنف
    [HttpPost]
    public async Task<IActionResult> Delete(
        int id,
        string? returnUrl)
    {
        var result = await _menuService.DeleteAsync(id);

        TempData[result.IsSuccess ? "Success" : "Error"] =
            result.IsSuccess
                ? "The dish was removed from the menu."
                : result.Error;

        return RedirectBack(returnUrl);
    }
}
