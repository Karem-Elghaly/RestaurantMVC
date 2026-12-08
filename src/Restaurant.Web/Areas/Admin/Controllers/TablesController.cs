using FluentValidation;                              // عشان IValidator
using Microsoft.AspNetCore.Authorization;            // عشان [Authorize]
using Microsoft.AspNetCore.Mvc;                      // عشان IActionResult
using Restaurant.Application.Common;                 // عشان NotFoundException
using Restaurant.Application.DTOs;                   // عشان TableDto
using Restaurant.Application.Interfaces.Services;    // عشان IReservationService
using Restaurant.Web.Extensions;                     // عشان AddToModelState

namespace Restaurant.Web.Areas.Admin.Controllers; // مساحة اسم الـ Controllers بتاعة الأدمن

[Authorize(Roles = AdminRoles.AdminOnly)] // إدارة الطاولات للأدمن بس
public class TablesController : AdminControllerBase
{
    private readonly IReservationService _reservationService; // الطاولات جزء من خدمة الحجوزات
    private readonly IValidator<TableDto> _validator;         // قواعد الفورم

    public TablesController(IReservationService reservationService, IValidator<TableDto> validator)
    {
        _reservationService = reservationService;
        _validator = validator;
    }

    // الخدمة مفيهاش "هات طاولة بالـ Id"، فبنجيب القايمة (قليلة) ونلاقيها
    private async Task<TableDto> FindAsync(int id)
        => (await _reservationService.GetTablesAsync()).FirstOrDefault(t => t.Id == id)
           ?? throw new NotFoundException("Table", id);

    // GET: /Admin/Tables
    public async Task<IActionResult> Index() => View(await _reservationService.GetTablesAsync());

    // GET: /Admin/Tables/Create
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var tables = await _reservationService.GetTablesAsync();

        return View("Form", new TableDto
        {
            Number = tables.Count == 0 ? 1 : tables.Max(t => t.Number) + 1, // نقترح الرقم التالي
            Capacity = 2,
            IsActive = true
        });
    }

    // POST: /Admin/Tables/Create
    [HttpPost]
    public async Task<IActionResult> Create(TableDto dto)
    {
        dto.Id = 0; // إضافة جديدة دايماً

        var validation = await _validator.ValidateAsync(dto);
        if (!validation.IsValid)
        {
            validation.AddToModelState(ModelState);
            return View("Form", dto);
        }

        var result = await _reservationService.SaveTableAsync(dto);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(nameof(TableDto.Number), result.Error!); // الخطأ المتوقع: الرقم متكرر
            return View("Form", dto);
        }

        TempData["Success"] = $"Table {dto.Number} was added.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Admin/Tables/Edit/3
    [HttpGet]
    public async Task<IActionResult> Edit(int id) => View("Form", await FindAsync(id));

    // POST: /Admin/Tables/Edit/3
    [HttpPost]
    public async Task<IActionResult> Edit(int id, TableDto dto)
    {
        await FindAsync(id); // بيتأكد إنها موجودة
        dto.Id = id;         // الـ Id من الرابط مش من الفورم

        var validation = await _validator.ValidateAsync(dto);
        if (!validation.IsValid)
        {
            validation.AddToModelState(ModelState);
            return View("Form", dto);
        }

        var result = await _reservationService.SaveTableAsync(dto);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(nameof(TableDto.Number), result.Error!);
            return View("Form", dto);
        }

        TempData["Success"] = $"Table {dto.Number} was updated.";
        return RedirectToAction(nameof(Index));
    }

    // POST: /Admin/Tables/Toggle: إيقاف طاولة (كسر مثلاً) أو إعادتها بضغطة
    [HttpPost]
    public async Task<IActionResult> Toggle(int id)
    {
        var dto = await FindAsync(id);
        dto.IsActive = !dto.IsActive; // اعكس الحالة

        var result = await _reservationService.SaveTableAsync(dto);

        TempData[result.IsSuccess ? "Success" : "Error"] = result.IsSuccess
            ? $"Table {dto.Number} is now {(dto.IsActive ? "open for bookings" : "closed for bookings")}."
            : result.Error;

        return RedirectToAction(nameof(Index));
    }

    // POST: /Admin/Tables/Delete
    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _reservationService.DeleteTableAsync(id); // بتفشل لو عليها حجوزات جاية

        TempData[result.IsSuccess ? "Success" : "Error"] = result.IsSuccess ? "The table was removed." : result.Error;
        return RedirectToAction(nameof(Index));
    }
}