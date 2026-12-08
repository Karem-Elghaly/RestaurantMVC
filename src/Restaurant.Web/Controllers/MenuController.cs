using Microsoft.AspNetCore.Mvc;                      // عشان Controller وIActionResult
using Restaurant.Application.Interfaces.Services;    // عشان IMenuService وICategoryService وIReviewService
using Restaurant.Web.Extensions;                     // عشان GetUserId
using Restaurant.Web.ViewModels;                     // عشان الـ ViewModels

namespace Restaurant.Web.Controllers; // مساحة اسم الـ Controllers

public class MenuController : Controller // المنيو متاح للضيوف كمان، فمفيش [Authorize]
{
    private const int PageSize = 9; // عدد الأصناف في الصفحة

    private readonly IMenuService _menuService;         // خدمة المنيو
    private readonly ICategoryService _categoryService; // خدمة التصنيفات
    private readonly IReviewService _reviewService;     // خدمة التقييمات

    public MenuController(IMenuService menuService, ICategoryService categoryService, IReviewService reviewService)
    {
        _menuService = menuService;         // الـ DI بيحقن الخدمات
        _categoryService = categoryService;
        _reviewService = reviewService;
    }

    // GET: /Menu?q=pizza&categoryId=2&sort=price_asc&page=2
    public async Task<IActionResult> Index(string? q, int? categoryId, string? sort, int page = 1)
    {
        q = string.IsNullOrWhiteSpace(q) ? null : q.Trim();   // نص فاضي يبقى null (مفيش بحث)
        if (q is { Length: > 100 }) q = q[..100];             // حد أقصى لطول البحث
        sort = string.IsNullOrWhiteSpace(sort) ? null : sort; // نفس الفكرة للترتيب
        page = Math.Max(1, page);                             // الصفحة مينفعش تكون صفر أو سالب

        var items = await _menuService.GetMenuAsync(q, categoryId, sort, page, PageSize, HttpContext.GetUserId());

        // لو طلب صفحة أكبر من آخر صفحة (رابط قديم مثلاً) نوديه لآخر صفحة بدل ما يشوف صفحة فاضية
        if (items.TotalPages > 0 && page > items.TotalPages)
            return RedirectToAction(nameof(Index), new { q, categoryId, sort, page = items.TotalPages });

        return View(new MenuIndexViewModel
        {
            Items = items,                                      // الأصناف
            Categories = await _categoryService.GetAllAsync(),  // التصنيفات
            Search = q,
            CategoryId = categoryId,
            Sort = sort
        });
    }

    // GET: /Menu/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var userId = HttpContext.GetUserId(); // المستخدم الحالي (null لو ضيف)

        var item = await _menuService.GetByIdAsync(id, userId); // لو الصنف مش موجود بترمي NotFoundException والـ Middleware بيحوّلها لـ 404

        return View(new MenuDetailsViewModel
        {
            Item = item,
            Reviews = await _reviewService.GetByMenuItemAsync(id),
            CanReview = userId is not null && await _reviewService.CanReviewAsync(userId, id) // الضيف مش بيقيّم
        });
    }
}