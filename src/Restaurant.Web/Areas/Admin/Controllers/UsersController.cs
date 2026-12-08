using Microsoft.AspNetCore.Authorization;            // عشان [Authorize]
using Microsoft.AspNetCore.Identity;                 // عشان UserManager
using Microsoft.AspNetCore.Mvc;                      // عشان IActionResult
using Microsoft.EntityFrameworkCore;                 // عشان CountAsync وToListAsync على UserManager.Users
using Restaurant.Infrastructure.Identity;            // عشان ApplicationUser وApplicationRole
using Restaurant.Web.Extensions;                     // عشان GetUserId
using Restaurant.Web.ViewModels.Admin;               // عشان ViewModels

namespace Restaurant.Web.Areas.Admin.Controllers; // مساحة اسم الـ Controllers بتاعة الأدمن

[Authorize(Roles = AdminRoles.AdminOnly)] // إدارة المستخدمين والأدوار للأدمن بس
public class UsersController : AdminControllerBase
{
    private const int PageSize = 20; // عدد المستخدمين في الصفحة

    // الأدوار المسموح تعيينها، وأي قيمة تانية بتترفض (حد ممكن يعدّل الـ HTML ويبعت دور من عنده)
    private static readonly string[] AllRoles =
        { ApplicationRole.Names.Admin, ApplicationRole.Names.Staff, ApplicationRole.Names.Customer };

    private readonly UserManager<ApplicationUser> _userManager; // إدارة المستخدمين
    private readonly ILogger<UsersController> _logger;          // سجل بكل تغيير في الصلاحيات

    public UsersController(UserManager<ApplicationUser> userManager, ILogger<UsersController> logger)
    {
        _userManager = userManager;
        _logger = logger;
    }

    // لو المستخدم عنده أكتر من دور (حالة قديمة)، بنعرض الأعلى
    private static string TopRole(IEnumerable<string> roles)
    {
        var set = roles.ToHashSet();
        if (set.Contains(ApplicationRole.Names.Admin)) return ApplicationRole.Names.Admin;
        if (set.Contains(ApplicationRole.Names.Staff)) return ApplicationRole.Names.Staff;
        return ApplicationRole.Names.Customer;
    }

    // الأدمن بيعطّل الحساب بتاريخ قفل بعيد جداً، فبنفرق بينه وبين القفل المؤقت بعد الغلط في الباسورد
    private static bool IsDisabled(ApplicationUser user) => user.LockoutEnd > DateTimeOffset.UtcNow.AddYears(50);
    private static bool IsLocked(ApplicationUser user) => user.LockoutEnd > DateTimeOffset.UtcNow;

    private IActionResult RedirectBack(string? returnUrl)
        => !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction(nameof(Index));

    // GET: /Admin/Users?q=ahmed&page=2
    public async Task<IActionResult> Index(string? q, int page = 1)
    {
        q = string.IsNullOrWhiteSpace(q) ? null : q.Trim();
        page = Math.Max(1, page);

        var query = _userManager.Users.AsNoTracking(); // قراءة فقط
        if (q is not null)
            query = query.Where(u => u.Email!.Contains(q) || u.FullName.Contains(q)); // بحث بالإيميل أو الاسم

        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        if (page > totalPages) page = totalPages; // صفحة أكبر من الموجود

        var users = await query
            .OrderBy(u => u.CreatedAt).ThenBy(u => u.Id) // ترتيب ثابت للترقيم
            .Skip((page - 1) * PageSize).Take(PageSize)
            .ToListAsync();

        var currentUserId = HttpContext.GetUserId();
        var rows = new List<UserRowViewModel>();

        foreach (var user in users) // استعلام صغير لكل مستخدم في الصفحة (20 بالكتير)
        {
            var roles = await _userManager.GetRolesAsync(user);
            rows.Add(new UserRowViewModel
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email ?? string.Empty,
                Role = TopRole(roles),
                CreatedAt = user.CreatedAt,
                IsLocked = IsLocked(user),
                IsDisabled = IsDisabled(user),
                IsCurrentUser = user.Id == currentUserId
            });
        }

        return View(new UsersIndexViewModel
        {
            Users = rows,
            Roles = AllRoles,
            Search = q,
            PageNumber = page,
            TotalPages = totalPages,
            TotalCount = total
        });
    }

    // POST: /Admin/Users/ChangeRole
    [HttpPost]
    public async Task<IActionResult> ChangeRole(string id, string role, string? returnUrl)
    {
        if (!AllRoles.Contains(role)) // الدور لازم يكون من القايمة
        {
            TempData["Error"] = "Unknown role.";
            return RedirectBack(returnUrl);
        }

        if (id == HttpContext.GetUserId()) // الأدمن ميغيّرش دور نفسه، وإلا ممكن يقفل على نفسه
        {
            TempData["Error"] = "You can't change your own role.";
            return RedirectBack(returnUrl);
        }

        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
        {
            TempData["Error"] = "That user no longer exists.";
            return RedirectBack(returnUrl);
        }

        var current = await _userManager.GetRolesAsync(user);

        // حماية: مينفعش نشيل آخر أدمن، وإلا محدش هيقدر يدير النظام تاني
        if (current.Contains(ApplicationRole.Names.Admin) && role != ApplicationRole.Names.Admin)
        {
            var admins = await _userManager.GetUsersInRoleAsync(ApplicationRole.Names.Admin);
            if (admins.Count <= 1)
            {
                TempData["Error"] = "This is the last admin account, so it can't be demoted.";
                return RedirectBack(returnUrl);
            }
        }

        // الترتيب مهم: بنضيف الدور الجديد الأول وبعدين نشيل القديم، فلو حاجة فشلت المستخدم مبيفضلش من غير أي دور
        if (!current.Contains(role))
        {
            var added = await _userManager.AddToRoleAsync(user, role);
            if (!added.Succeeded)
            {
                TempData["Error"] = "The role couldn't be changed. Please try again.";
                return RedirectBack(returnUrl);
            }
        }

        var toRemove = current.Where(r => r != role).ToList();
        if (toRemove.Count > 0)
        {
            var removed = await _userManager.RemoveFromRolesAsync(user, toRemove);
            if (!removed.Succeeded)
            {
                TempData["Error"] = "The new role was added, but the old one couldn't be removed. Please try again.";
                return RedirectBack(returnUrl);
            }
        }

        await _userManager.UpdateSecurityStampAsync(user); // بيلغي جلساتها القديمة، فالمستخدم يسجل دخول من جديد بالصلاحيات الجديدة (في خلال دقيقة)

        _logger.LogInformation("Admin {AdminId} changed the role of {UserId} to {Role}", HttpContext.GetUserId(), user.Id, role);

        TempData["Success"] = $"{user.FullName} is now {role}. They'll be asked to sign in again.";
        return RedirectBack(returnUrl);
    }

    // POST: /Admin/Users/ToggleAccess: تعطيل حساب أو إعادته
    [HttpPost]
    public async Task<IActionResult> ToggleAccess(string id, string? returnUrl)
    {
        if (id == HttpContext.GetUserId())
        {
            TempData["Error"] = "You can't disable your own account.";
            return RedirectBack(returnUrl);
        }

        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
        {
            TempData["Error"] = "That user no longer exists.";
            return RedirectBack(returnUrl);
        }

        if (await _userManager.IsInRoleAsync(user, ApplicationRole.Names.Admin)) // أبسط حماية من تعطيل آخر أدمن
        {
            TempData["Error"] = "Admin accounts can't be disabled. Change the role first.";
            return RedirectBack(returnUrl);
        }

        if (IsLocked(user)) // مقفول (معطّل أو مؤقت) فبنفتحه
        {
            await _userManager.SetLockoutEndDateAsync(user, null);
            await _userManager.ResetAccessFailedCountAsync(user);
            TempData["Success"] = $"{user.FullName} can sign in again.";
        }
        else // شغال فبنعطله
        {
            await _userManager.SetLockoutEnabledAsync(user, true); // القفل لازم يكون مفعّل على الحساب
            await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddYears(100));
            await _userManager.UpdateSecurityStampAsync(user);     // بيطرده من أي جلسة شغالة
            TempData["Success"] = $"{user.FullName} was disabled and signed out.";
        }

        _logger.LogInformation("Admin {AdminId} toggled access for {UserId}", HttpContext.GetUserId(), user.Id);
        return RedirectBack(returnUrl);
    }
}