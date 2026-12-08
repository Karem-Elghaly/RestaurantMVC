using System.Globalization;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Restaurant.Application.Common;
using Restaurant.Application.DTOs;
using Restaurant.Application.Interfaces.Services;
using Restaurant.Infrastructure.Identity;
using Restaurant.Web.Extensions;
using Restaurant.Web.ViewModels;

namespace Restaurant.Web.Controllers;

[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class ReservationsController : Controller
{
    private const int MaxDaysAhead = 60;

    private static readonly string[] TimeSlots = Enumerable.Range(0, 21)
        .Select(i => TimeSpan.FromMinutes(12 * 60 + i * 30)
        .ToString(@"hh\:mm", CultureInfo.InvariantCulture))
        .ToArray();

    private readonly IReservationService _reservationService;
    private readonly IValidator<CreateReservationDto> _validator;
    private readonly UserManager<ApplicationUser> _userManager;

    public ReservationsController(
        IReservationService reservationService,
        IValidator<CreateReservationDto> validator,
        UserManager<ApplicationUser> userManager)
    {
        _reservationService = reservationService;
        _validator = validator;
        _userManager = userManager;
    }

    private string UserId => HttpContext.GetUserId()!;

    private ReservationFormViewModel Fill(ReservationFormViewModel vm)
    {
        var today = RestaurantClock.Now.Date;

        vm.TimeSlots = TimeSlots;
        vm.MinDate = today;
        vm.MaxDate = today.AddDays(MaxDaysAhead);

        return vm;
    }

    // GET: /Reservations
    public async Task<IActionResult> Index()
        => View(await _reservationService.GetUserReservationsAsync(UserId));

    // GET: /Reservations/Create
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var user = await _userManager.GetUserAsync(User);

        return View(Fill(new ReservationFormViewModel
        {
            CustomerName = user?.FullName ?? string.Empty,
            PhoneNumber = user?.PhoneNumber ?? string.Empty,
            Time = "19:00",
            GuestsCount = 2
        }));
    }

    // POST: /Reservations/Create
    [HttpPost]
    public async Task<IActionResult> Create(ReservationFormViewModel vm)
    {
        var timeOk = vm.Time is not null && TimeSlots.Contains(vm.Time);

        if (vm.Date is null)
            ModelState.AddModelError(nameof(vm.Date), "Choose a date.");

        if (!timeOk)
            ModelState.AddModelError(nameof(vm.Time), "Choose a time.");

        var when = default(DateTime);

        if (vm.Date is not null && timeOk)
        {
            when = vm.Date.Value.Date +
                TimeSpan.ParseExact(vm.Time!, @"hh\:mm", CultureInfo.InvariantCulture);
        }

        var dto = new CreateReservationDto
        {
            CustomerName = vm.CustomerName?.Trim() ?? string.Empty,
            PhoneNumber = vm.PhoneNumber?.Trim() ?? string.Empty,
            ReservationDate = when,
            GuestsCount = vm.GuestsCount,
            SpecialRequest = vm.SpecialRequest?.Trim()
        };

        var validation = await _validator.ValidateAsync(dto);

        foreach (var error in validation.Errors)
        {
            if (error.PropertyName == nameof(CreateReservationDto.ReservationDate))
            {
                if (vm.Date is not null && timeOk)
                {
                    ModelState.AddModelError(nameof(vm.Date), error.ErrorMessage);
                }
            }
            else
            {
                ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
            }
        }

        if (!ModelState.IsValid)
            return View(Fill(vm));

        var result = await _reservationService.CreateAsync(UserId, dto);

        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(Fill(vm));
        }

        TempData["Success"] = "Request sent. We'll confirm your booking shortly.";

        return RedirectToAction(nameof(Index));
    }

    // POST: /Reservations/Cancel/5
    [HttpPost]
    public async Task<IActionResult> Cancel(int id)
    {
        var result = await _reservationService.CancelAsync(id, UserId);

        TempData[result.IsSuccess ? "Success" : "Error"] =
            result.IsSuccess
                ? "Your booking was cancelled."
                : result.Error;

        return RedirectToAction(nameof(Index));
    }
}