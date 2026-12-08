using Microsoft.AspNetCore.Mvc;                      // عشان IActionResult
using Restaurant.Application.Interfaces.Services;    // عشان IDashboardService

namespace Restaurant.Web.Areas.Admin.Controllers; // مساحة اسم الـ Controllers بتاعة الأدمن

public class DashboardController : AdminControllerBase // أدمن وموظف
{
    private readonly IDashboardService _dashboard; // خدمة الإحصائيات

    public DashboardController(IDashboardService dashboard) => _dashboard = dashboard; // الـ DI بيحقنها

    // GET: /Admin
    public async Task<IActionResult> Index() => View(await _dashboard.GetDashboardAsync());
}