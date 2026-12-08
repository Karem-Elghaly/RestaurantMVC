using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Restaurant.Application.Interfaces.Services;
using Restaurant.Web.Extensions;

namespace Restaurant.Web.Controllers;

[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class FavoritesController : Controller
{
    private readonly IFavoriteService _favoriteService;

    public FavoritesController(IFavoriteService favoriteService)
        => _favoriteService = favoriteService;

    // GET: /Favorites
    public async Task<IActionResult> Index()
        => View(await _favoriteService.GetUserFavoritesAsync(
            HttpContext.GetUserId()!));

    // POST: /Favorites/Toggle
    [HttpPost]
    public async Task<IActionResult> Toggle(int menuItemId, string? returnUrl = null)
    {
        var result = await _favoriteService.ToggleAsync(
            HttpContext.GetUserId()!,
            menuItemId);

        if (Request.IsAjax())
        {
            if (!result.IsSuccess)
                return BadRequest(new
                {
                    success = false,
                    message = result.Error
                });

            return Json(new
            {
                success = true,
                isFavorite = result.Data,
                message = result.Data
                    ? "Saved to your favorites."
                    : "Removed from your favorites."
            });
        }

        if (!result.IsSuccess)
            TempData["Error"] = result.Error;

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);

        return RedirectToAction(nameof(Index));
    }
}