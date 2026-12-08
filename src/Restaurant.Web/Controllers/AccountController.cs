using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

using Restaurant.Application.Interfaces.Services;
using Restaurant.Infrastructure.Identity;
using Restaurant.Web.Extensions;
using Restaurant.Web.ViewModels;

namespace Restaurant.Web.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ICartService _cartService;
    private readonly ILogger<AccountController> _logger;

    public AccountController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ICartService cartService,
        ILogger<AccountController> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _cartService = cartService;
        _logger = logger;
    }

    // دمج سلة الضيف مع سلة المستخدم بعد تسجيل الدخول
    private async Task MergeGuestCartAsync(string userId)
    {
        var guestId = HttpContext.GetGuestId();

        if (guestId is null)
            return;

        await _cartService.MergeGuestCartAsync(guestId, userId);

        HttpContext.ClearGuestId();
    }

    // تحديد وجهة المستخدم بعد تسجيل الدخول
    private async Task<IActionResult> RedirectAfterLoginAsync(
        ApplicationUser user,
        string? returnUrl)
    {
        if (!string.IsNullOrEmpty(returnUrl) &&
            Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        if (await _userManager.IsInRoleAsync(
            user,
            ApplicationRole.Names.Admin))
        {
            return RedirectToAction(
                "Index",
                "Dashboard",
                new { area = "Admin" });
        }

        return RedirectToAction("Index", "Home");
    }

    // ============ Register ============

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        return View(new RegisterViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var email = model.Email.Trim();

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = model.FullName.Trim(),
            PhoneNumber = model.PhoneNumber?.Trim()
        };

        var result = await _userManager.CreateAsync(
            user,
            model.Password);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(
                    string.Empty,
                    error.Description);
            }

            return View(model);
        }

        var roleResult = await _userManager.AddToRoleAsync(
            user,
            ApplicationRole.Names.Customer);

        if (!roleResult.Succeeded)
        {
            _logger.LogError(
                "Failed to assign Customer role to {Email}",
                email);

            await _userManager.DeleteAsync(user);

            ModelState.AddModelError(
                string.Empty,
                "Account creation failed. Please try again.");

            return View(model);
        }

        await _signInManager.SignInAsync(
            user,
            isPersistent: false);

        await MergeGuestCartAsync(user.Id);

        _logger.LogInformation(
            "New customer registered: {Email}",
            user.Email);

        TempData["Success"] =
            $"Welcome, {user.FullName}! Your account has been created.";

        return RedirectToAction("Index", "Home");
    }

    // ============ Login ============

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        return View(new LoginViewModel
        {
            ReturnUrl = returnUrl
        });
    }

    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var email = model.Email.Trim();

        var result = await _signInManager.PasswordSignInAsync(
            email,
            model.Password,
            model.RememberMe,
            lockoutOnFailure: true);

        if (result.Succeeded)
        {
            var user = await _userManager.FindByEmailAsync(email);

            if (user is null)
                return RedirectToAction("Index", "Home");

            await MergeGuestCartAsync(user.Id);

            return await RedirectAfterLoginAsync(
                user,
                model.ReturnUrl);
        }

        // التمييز بين الحساب المعطّل والقفل المؤقت
        if (result.IsLockedOut)
        {
            _logger.LogWarning(
                "Locked-out login attempt for {Email}",
                email);

            var lockedUser = await _userManager.FindByEmailAsync(email);

            var disabled =
                lockedUser?.LockoutEnd >
                DateTimeOffset.UtcNow.AddYears(50);

            ModelState.AddModelError(
                string.Empty,
                disabled
                    ? "This account has been disabled. Please contact the restaurant."
                    : "Too many failed attempts. Your account is locked for 10 minutes.");

            return View(model);
        }

        // رسالة موحدة لحماية خصوصية الحسابات
        ModelState.AddModelError(
            string.Empty,
            "Invalid email or password.");

        return View(model);
    }

    // ============ Logout ============

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();

        return RedirectToAction("Index", "Home");
    }

    // ============ Access Denied ============

    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        return View();
    }

    // ============ Profile ============

    [HttpGet]
    [Authorize]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Profile()
    {
        var user = await _userManager.GetUserAsync(User);

        if (user is null)
            return RedirectToAction(nameof(Login));

        return View(new ProfileViewModel
        {
            Email = user.Email ?? string.Empty,
            FullName = user.FullName,
            PhoneNumber = user.PhoneNumber,
            Address = user.Address
        });
    }

    [HttpPost]
    [Authorize]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Profile(ProfileViewModel model)
    {
        var user = await _userManager.GetUserAsync(User);

        if (user is null)
            return RedirectToAction(nameof(Login));

        // الإيميل لا يتم تعديله من الفورم
        model.Email = user.Email ?? string.Empty;

        if (!ModelState.IsValid)
            return View(model);

        user.FullName = model.FullName.Trim();
        user.PhoneNumber = model.PhoneNumber?.Trim();
        user.Address = model.Address?.Trim();

        var result = await _userManager.UpdateAsync(user);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(
                    string.Empty,
                    error.Description);
            }

            return View(model);
        }

        TempData["Success"] =
            "Your profile has been updated.";

        return RedirectToAction(nameof(Profile));
    }
}