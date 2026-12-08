using Microsoft.EntityFrameworkCore;                   // عشان CountAsync وSumAsync وToListAsync
using Restaurant.Application.Common;                   // عشان RestaurantClock
using Restaurant.Application.DTOs;                     // عشان DashboardDto
using Restaurant.Application.Interfaces.Repositories;  // عشان IUnitOfWork
using Restaurant.Application.Interfaces.Services;      // عشان IDashboardService
using Restaurant.Domain.Enums;                         // عشان OrderStatus وPaymentStatus وReservationStatus

namespace Restaurant.Application.Services; // مساحة اسم الـ Services

public class DashboardService : IDashboardService // بينفذ عقد إحصائيات الأدمن
{
    private readonly IUnitOfWork _uow; // الـ Unit of Work

    public DashboardService(IUnitOfWork uow) => _uow = uow; // الـ Constructor Injection

    public async Task<DashboardDto> GetDashboardAsync()
    {
        var todayStart = RestaurantClock.TodayStartUtc; // بداية النهارده بتوقيت UTC (CreatedAt متخزن UTC)

        // الطلبات الملغية مش بتتحسب في أي إحصائية
        var activeOrders = _uow.Orders.Query().AsNoTracking().Where(o => o.Status != OrderStatus.Cancelled);

        // الإيراد بيتحسب من الطلبات اللي اتدفعت فعلاً (أونلاين أو كاش اتسلّم)
        var paidOrders = activeOrders.Where(o => o.PaymentStatus == PaymentStatus.Paid);

        var dto = new DashboardDto
        {
            // (decimal?) و?? 0 عشان SUM على جدول فاضي بيرجع null مش صفر
            TodaySales = await paidOrders.Where(o => o.CreatedAt >= todayStart).SumAsync(o => (decimal?)o.Total) ?? 0,
            TotalRevenue = await paidOrders.SumAsync(o => (decimal?)o.Total) ?? 0,

            TodayOrdersCount = await activeOrders.CountAsync(o => o.CreatedAt >= todayStart),
            TotalOrdersCount = await activeOrders.CountAsync(),

            PendingOrdersCount = await activeOrders.CountAsync(o => o.Status == OrderStatus.Pending),
            PendingReservationsCount = await _uow.Reservations.CountAsync(r => r.Status == ReservationStatus.Pending)
        };

        // أكتر 5 أصناف مبيعاً: بنجمع سطور الطلبات بالصنف
        dto.TopSellingItems = await _uow.OrderItems.Query()
            .AsNoTracking()
            .Where(oi => oi.Order.Status != OrderStatus.Cancelled)
            .GroupBy(oi => oi.MenuItemId)                      // مجموعة لكل صنف
            .Select(g => new TopSellingItemDto
            {
                ItemName = g.Max(x => x.ItemName),             // الاسم (Max عشان نختار قيمة واحدة من المجموعة)
                QuantitySold = g.Sum(x => x.Quantity),         // مجموع الكميات
                Revenue = g.Sum(x => x.UnitPrice * x.Quantity) // مجموع الإيراد
            })
            .OrderByDescending(x => x.QuantitySold)            // الأكتر مبيعاً أول
            .Take(5)
            .ToListAsync();

        // مبيعات آخر 7 أيام: بنجيب الصفوف الخفيفة ونجمعها في الذاكرة بتوقيت المطعم
        var fromUtc = todayStart.AddDays(-6); // بداية أول يوم من الـ 7

        var rows = await activeOrders
            .Where(o => o.CreatedAt >= fromUtc)
            .Select(o => new { o.CreatedAt, o.Total, IsPaid = o.PaymentStatus == PaymentStatus.Paid }) // أعمدة قليلة بس
            .ToListAsync();

        var today = RestaurantClock.Now.Date; // النهارده بالتاريخ المحلي

        // بنبني الـ 7 أيام كلها (حتى اللي مفيهاش مبيعات بتظهر بصفر عشان الرسم البياني ميبقاش مقطوع)
        dto.Last7DaysSales = Enumerable.Range(0, 7)
            .Select(i => today.AddDays(-(6 - i)))              // من أقدم يوم لأحدث يوم
            .Select(day =>
            {
                var dayRows = rows.Where(r => RestaurantClock.UtcToLocal(r.CreatedAt).Date == day).ToList();
                return new DailySalesDto
                {
                    Date = day,                                                       // اليوم
                    Sales = dayRows.Where(r => r.IsPaid).Sum(r => r.Total),           // المبيعات المدفوعة
                    OrdersCount = dayRows.Count                                       // عدد الطلبات
                };
            })
            .ToList();

        return dto;
    }
}