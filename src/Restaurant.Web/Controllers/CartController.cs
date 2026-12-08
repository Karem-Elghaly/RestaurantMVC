using Microsoft.AspNetCore.Mvc;                      // عشان Controller وIActionResult
using Restaurant.Application.Common;                 // عشان Result
using Restaurant.Application.DTOs;                   // عشان CartDto
using Restaurant.Application.Interfaces.Services;    // عشان ICartService
using Restaurant.Web.Extensions;                     // عشان GetCartOwnerId وIsAjax وEgp

namespace Restaurant.Web.Controllers; // مساحة اسم الـ Controllers

public class CartController : Controller // السلة مفتوحة للضيوف، فمفيش [Authorize]
{
    private readonly ICartService _cartService; // خدمة السلة

    public CartController(ICartService cartService) => _cartService = cartService; // الـ DI بيحقنها

    // GET: /Cart
    public async Task<IActionResult> Index()
        => View(await _cartService.GetCartAsync(HttpContext.GetCartOwnerId())); // سلة المستخدم أو الضيف الحالي

    // POST: /Cart/Add
    [HttpPost]
    public async Task<IActionResult> Add(int menuItemId, int quantity = 1, string? returnUrl = null)
    {
        var result = await _cartService.AddItemAsync(HttpContext.GetCartOwnerId(), menuItemId, quantity);

        if (Request.IsAjax()) return AjaxResult(result, "Added to your cart."); // طلب JavaScript: نرد JSON

        // من غير JavaScript: نحط الرسالة في TempData ونرجّعه لنفس الصفحة
        TempData[result.IsSuccess ? "Success" : "Error"] = result.IsSuccess ? "Added to your cart." : result.Error;

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) // IsLocalUrl بتمنع Open Redirect
            return LocalRedirect(returnUrl);

        return RedirectToAction("Index", "Menu");
    }

    // POST: /Cart/Update
    [HttpPost]
    public async Task<IActionResult> Update(int itemId, int quantity)
    {
        var result = await _cartService.UpdateQuantityAsync(HttpContext.GetCartOwnerId(), itemId, quantity);

        if (Request.IsAjax()) return AjaxResult(result, "Cart updated.", itemId);

        if (!result.IsSuccess) TempData["Error"] = result.Error; // الخطأ بس، التحديث الناجح واضح من الصفحة نفسها
        return RedirectToAction(nameof(Index));
    }

    // POST: /Cart/Remove
    [HttpPost]
    public async Task<IActionResult> Remove(int itemId)
    {
        var result = await _cartService.RemoveItemAsync(HttpContext.GetCartOwnerId(), itemId);

        if (Request.IsAjax()) return AjaxResult(result, "Removed from your cart.", itemId);

        TempData[result.IsSuccess ? "Success" : "Error"] = result.IsSuccess ? "Removed from your cart." : result.Error;
        return RedirectToAction(nameof(Index));
    }

    // بتحوّل نتيجة الـ Service لـ JSON بالأرقام اللي الصفحة محتاجاها عشان تتحدث من غير Reload
    private IActionResult AjaxResult(Result<CartDto> result, string message, int? itemId = null)
    {
        if (!result.IsSuccess)
            return BadRequest(new { success = false, message = result.Error }); // 400 ومعاها سبب الفشل

        var cart = result.Data!;                                               // السلة المحدثة
        var line = itemId is null ? null : cart.Items.FirstOrDefault(i => i.Id == itemId); // السطر اللي اتعدّل (null لو اتحذف)

        return Json(new
        {
            success = true,
            message,
            count = cart.ItemsCount,                                           // عدد القطع لشارة الهيدر
            total = cart.Total.Egp(),                                          // الإجمالي منسق
            quantity = line?.Quantity,                                         // الكمية الجديدة للسطر
            lineTotal = line?.LineTotal.Egp(),                                 // إجمالي السطر
            removed = itemId.HasValue && line is null,                         // السطر اتشال؟
            isEmpty = cart.Items.Count == 0                                    // السلة بقت فاضية؟
        });
    }
}