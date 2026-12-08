using Restaurant.Application.DTOs; // عشان DashboardDto

namespace Restaurant.Application.Interfaces.Services; // مساحة اسم عقود الـ Services

public interface IDashboardService // عقد إحصائيات لوحة الأدمن
{
    Task<DashboardDto> GetDashboardAsync(); // جيب كل الأرقام والرسوم البيانية في استدعاء واحد
}