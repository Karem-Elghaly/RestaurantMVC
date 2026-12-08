using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Restaurant.Infrastructure.Identity;

namespace Restaurant.Web.Areas.Admin.Controllers;

public static class AdminRoles
{
    public const string AdminOnly = ApplicationRole.Names.Admin;

    public const string Staff =
        ApplicationRole.Names.Admin + "," + ApplicationRole.Names.Staff;
}

[Area("Admin")]
[Authorize(Roles = AdminRoles.Staff)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public abstract class AdminControllerBase : Controller
{
    // الـ Controllers اللي للأدمن بس بتضيف:
    // [Authorize(Roles = AdminRoles.AdminOnly)]
    // وفلاتر Authorize المتعددة بتتجمع بـ AND.
}