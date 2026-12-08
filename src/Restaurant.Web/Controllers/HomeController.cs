
using Microsoft.AspNetCore.Mvc;
using Restaurant.Application.Interfaces.Services;
using Restaurant.Web.Extensions;
using Restaurant.Web.ViewModels;

namespace Restaurant.Web.Controllers;

public class HomeController : Controller
{
    private readonly IMenuService _menuService;
    private readonly ICategoryService _categoryService;

    public HomeController(
        IMenuService menuService,
        ICategoryService categoryService)
    {
        _menuService = menuService;
        _categoryService = categoryService;
    }

    public async Task<IActionResult> Index()
    {
        var model = new HomeViewModel
        {
            Categories = await _categoryService.GetAllAsync(),
            PopularItems = await _menuService.GetPopularAsync(6)
        };

        return View(model);
    }

    // صفحة عرض الأخطاء
    [IgnoreAntiforgeryToken]
    [ResponseCache(
        Duration = 0,
        Location = ResponseCacheLocation.None,
        NoStore = true)]
    public IActionResult HttpError(int code = 500)
    {
        var model = code switch
        {
            404 => new HttpErrorViewModel
            {
                Code = 404,
                Title = "Page not found",
                Message = "The page you're looking for doesn't exist or has been moved."
            },

            403 => new HttpErrorViewModel
            {
                Code = 403,
                Title = "Access denied",
                Message = "You don't have permission to view this page."
            },

            413 => new HttpErrorViewModel
            {
                Code = 413,
                Title = "That's too large",
                Message = "The file or request you sent is bigger than we accept. Try a smaller one."
            },

            429 => new HttpErrorViewModel
            {
                Code = 429,
                Title = "Slow down a little",
                Message = "You've sent too many requests. Please wait a moment and try again."
            },

            _ => new HttpErrorViewModel
            {
                Code = code,
                Title = "Something went wrong",
                Message = "We hit an unexpected problem. Please try again in a moment."
            }
        };

        Response.StatusCode = code;

        return View(model);
    }
}
