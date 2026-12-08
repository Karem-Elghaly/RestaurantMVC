using Microsoft.AspNetCore.Mvc;                      // عشان ViewComponent وIViewComponentResult
using Restaurant.Application.Interfaces.Services;    // عشان ICartService
using Restaurant.Web.Extensions;                     // عشان GetUserId وGetGuestId

namespace Restaurant.Web.ViewComponents; // مساحة اسم الـ ViewComponents

// ViewComponent = جزء من صفحة بيجيب بياناته بنفسه (زي عداد السلة في الهيدر) من غير ما كل Controller يبعتها
public class CartCountViewComponent : ViewComponent
{
    private readonly ICartService _cartService; // خدمة السلة

    public CartCountViewComponent(ICartService cartService) => _cartService = cartService; // الـ DI بيحقنها

    public async Task<IViewComponentResult> InvokeAsync() // بتتنفذ لما الـ Layout ينادي الـ Component
    {
        // المستخدم المسجل أو الضيف الحالي. بنستخدم GetGuestId (مش GetCartOwnerId) عشان منعملش كوكي ضيف لكل زائر أو Bot بمجرد ما يفتح الصفحة
        var ownerId = HttpContext.GetUserId() ?? HttpContext.GetGuestId();

        var count = ownerId is null ? 0 : await _cartService.GetItemsCountAsync(ownerId); // مفيش صاحب يبقى السلة فاضية

        return View(count); // بنبعت الرقم لـ Default.cshtml
    }
}