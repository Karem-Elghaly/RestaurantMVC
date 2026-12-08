using FluentValidation;                              // عشان IValidator
using Microsoft.AspNetCore.Authorization;            // عشان [Authorize]
using Microsoft.AspNetCore.Mvc;                      // عشان IActionResult
using Restaurant.Application.Common;                 // عشان NotFoundException
using Restaurant.Application.DTOs;                   // عشان PromoCodeDto
using Restaurant.Application.Interfaces.Services;    // عشان IPromoCodeService
using Restaurant.Web.Extensions;                     // عشان AddToModelState

namespace Restaurant.Web.Areas.Admin.Controllers; // مساحة اسم الـ Controllers بتاعة الأدمن

[Authorize(Roles = AdminRoles.AdminOnly)] // أكواد الخصم للأدمن بس، لأنها بتأثر على الفلوس
public class PromoCodesController : AdminControllerBase
{
    private readonly IPromoCodeService _promoService;      // خدمة الأكواد
    private readonly IValidator<PromoCodeDto> _validator;  // قواعد الفورم

    public PromoCodesController(IPromoCodeService promoService, IValidator<PromoCodeDto> validator)
    {
        _promoService = promoService;
        _validator = validator;
    }

    private async Task<PromoCodeDto> FindAsync(int id) // نفس فكرة الطاولات: مفيش GetById في الخدمة
        => (await _promoService.GetAllAsync()).FirstOrDefault(p => p.Id == id)
           ?? throw new NotFoundException("Promo code", id);

    // GET: /Admin/PromoCodes
    public async Task<IActionResult> Index() => View(await _promoService.GetAllAsync());

    // GET: /Admin/PromoCodes/Create
    [HttpGet]
    public IActionResult Create() => View("Form", new PromoCodeDto()); // الـ DTO عنده قيم افتراضية (بعد شهر، 100 استخدام)

    // POST: /Admin/PromoCodes/Create
    [HttpPost]
    public async Task<IActionResult> Create(PromoCodeDto dto)
    {
        dto.Id = 0;        // إضافة جديدة
        dto.UsedCount = 0; // العداد بيبدأ من صفر مهما جه من المتصفح

        var validation = await _validator.ValidateAsync(dto);
        if (!validation.IsValid)
        {
            validation.AddToModelState(ModelState);
            return View("Form", dto);
        }

        var result = await _promoService.SaveAsync(dto);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(nameof(PromoCodeDto.Code), result.Error!); // الكود متكرر
            return View("Form", dto);
        }

        TempData["Success"] = $"Promo code {dto.Code.Trim().ToUpperInvariant()} was created.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Admin/PromoCodes/Edit/3
    [HttpGet]
    public async Task<IActionResult> Edit(int id) => View("Form", await FindAsync(id));

    // POST: /Admin/PromoCodes/Edit/3
    [HttpPost]
    public async Task<IActionResult> Edit(int id, PromoCodeDto dto)
    {
        var existing = await FindAsync(id); // الحالة الحقيقية

        dto.Id = id;
        dto.UsedCount = existing.UsedCount; // بنعرضه في الفورم بس، والـ Service مبتغيّرهوش أصلاً

        var validation = await _validator.ValidateAsync(dto);
        if (!validation.IsValid)
        {
            validation.AddToModelState(ModelState);
            return View("Form", dto);
        }

        var result = await _promoService.SaveAsync(dto);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(nameof(PromoCodeDto.Code), result.Error!);
            return View("Form", dto);
        }

        TempData["Success"] = "Promo code updated.";
        return RedirectToAction(nameof(Index));
    }

    // POST: /Admin/PromoCodes/Toggle: إيقاف كود أو تشغيله من غير ما نمسحه
    [HttpPost]
    public async Task<IActionResult> Toggle(int id)
    {
        var result = await _promoService.ToggleActiveAsync(id);

        if (!result.IsSuccess) TempData["Error"] = result.Error; // النجاح واضح من الصفحة نفسها
        return RedirectToAction(nameof(Index));
    }

    // POST: /Admin/PromoCodes/Delete
    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _promoService.DeleteAsync(id); // Soft Delete، فالطلبات القديمة اللي استخدمته سليمة

        TempData[result.IsSuccess ? "Success" : "Error"] = result.IsSuccess ? "Promo code removed." : result.Error;
        return RedirectToAction(nameof(Index));
    }
}