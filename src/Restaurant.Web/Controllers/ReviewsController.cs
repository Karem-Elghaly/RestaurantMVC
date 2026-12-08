using FluentValidation;                              // عشان IValidator
using Microsoft.AspNetCore.Authorization;            // عشان [Authorize]
using Microsoft.AspNetCore.Identity;                 // عشان UserManager
using Microsoft.AspNetCore.Mvc;                      // عشان Controller وIActionResult
using Restaurant.Application.DTOs;                   // عشان CreateReviewDto
using Restaurant.Application.Interfaces.Services;    // عشان IReviewService
using Restaurant.Infrastructure.Identity;            // عشان ApplicationUser
using Restaurant.Web.Extensions;                     // عشان GetUserId

namespace Restaurant.Web.Controllers; // مساحة اسم الـ Controllers

[Authorize] // التقييم محتاج حساب
public class ReviewsController : Controller
{
    private readonly IReviewService _reviewService;           // خدمة التقييمات
    private readonly IValidator<CreateReviewDto> _validator;  // الـ Validator اللي كتبناه في Application
    private readonly UserManager<ApplicationUser> _userManager; // عشان نجيب اسم المستخدم

    public ReviewsController(
        IReviewService reviewService, IValidator<CreateReviewDto> validator, UserManager<ApplicationUser> userManager)
    {
        _reviewService = reviewService;
        _validator = validator;
        _userManager = userManager;
    }

    // الاسم الظاهر للناس: "Ahmed M." بدل الاسم الكامل (حماية لخصوصية العميل)
    private static string ToDisplayName(string fullName)
    {
        var parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0) return "Guest";               // مفيش اسم
        return parts.Length == 1 ? parts[0] : $"{parts[0]} {parts[^1][0]}."; // الاسم الأول + أول حرف من الأخير
    }

    // POST: /Reviews/Create
    [HttpPost]
    public async Task<IActionResult> Create(CreateReviewDto dto)
    {
        var validation = await _validator.ValidateAsync(dto); // نفحص النجوم والتعليق بنفس قواعد Application
        if (!validation.IsValid)
        {
            TempData["Error"] = validation.Errors[0].ErrorMessage; // أول رسالة خطأ
            return RedirectToAction("Details", "Menu", new { id = dto.MenuItemId }, "reviews");
        }

        var user = await _userManager.GetUserAsync(User); // المستخدم الحالي
        var displayName = ToDisplayName(user?.FullName ?? string.Empty);

        var result = await _reviewService.AddAsync(HttpContext.GetUserId()!, displayName, dto);

        TempData[result.IsSuccess ? "Success" : "Error"] = result.IsSuccess ? "Thanks, your review is live." : result.Error;

        return RedirectToAction("Details", "Menu", new { id = dto.MenuItemId }, "reviews"); // "reviews" = الـ Fragment، ينزل الصفحة عند قسم التقييمات
    }
}