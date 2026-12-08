using Microsoft.AspNetCore.Mvc;                      // عشان IActionResult
using Restaurant.Application.Common;                 // عشان RestaurantClock
using Restaurant.Application.Interfaces.Services;    // عشان IReservationService
using Restaurant.Domain.Enums;                       // عشان ReservationStatus
using Restaurant.Web.Extensions;                     // عشان ToLabel
using Restaurant.Web.ViewModels.Admin;               // عشان AdminReservationsViewModel

namespace Restaurant.Web.Areas.Admin.Controllers; // مساحة اسم الـ Controllers بتاعة الأدمن

public class ReservationsController : AdminControllerBase // أدمن وموظف، لأن الرد على الحجوزات شغل الصالة
{
    private const int MaxPastRows = 50; // أقصى عدد حجوزات قديمة بنعرضها

    private readonly IReservationService _reservationService; // خدمة الحجوزات

    public ReservationsController(IReservationService reservationService)
        => _reservationService = reservationService; // الـ DI بيحقنها

    // GET: /Admin/Reservations?status=Pending
    public async Task<IActionResult> Index(ReservationStatus? status)
    {
        var all = await _reservationService.GetAllAsync(status); // كل الحجوزات بالفلتر
        var now = RestaurantClock.Now;                           // الوقت الحالي بتوقيت المطعم

        // الجاية الأقرب أول (اللي الأدمن محتاج يرد عليه)، واللي عدت الأحدث أول
        var past = all.Where(r => r.ReservationDate < now).OrderByDescending(r => r.ReservationDate).ToList();

        return View(new AdminReservationsViewModel
        {
            Status = status,
            Upcoming = all.Where(r => r.ReservationDate >= now).OrderBy(r => r.ReservationDate).ToList(),
            Past = past.Take(MaxPastRows).ToList(),
            PastTotal = past.Count
        });
    }

    // POST: /Admin/Reservations/UpdateStatus
    [HttpPost]
    public async Task<IActionResult> UpdateStatus(int id, ReservationStatus status, string? returnUrl)
    {
        var result = await _reservationService.UpdateStatusAsync(id, status); // الـ Service بتفرض الانتقالات المسموحة

        TempData[result.IsSuccess ? "Success" : "Error"] = result.IsSuccess
            ? $"Booking {status.ToLabel().ToLowerInvariant()}." // "Booking confirmed." أو declined أو cancelled
            : result.Error;

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) // نرجع لنفس الفلتر، وIsLocalUrl بتمنع Open Redirect
            return LocalRedirect(returnUrl);

        return RedirectToAction(nameof(Index));
    }
}