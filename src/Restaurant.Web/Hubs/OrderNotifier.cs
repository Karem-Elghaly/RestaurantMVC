using Microsoft.AspNetCore.SignalR;   // عشان IHubContext
using Restaurant.Application.DTOs;    // عشان OrderDto
using Restaurant.Web.Extensions;      // عشان ToMessage

namespace Restaurant.Web.Hubs; // مساحة اسم الـ Hubs

// الكلاس ده بيخلي الـ Controllers تبعت إشعارات من غير ما تعرف تفاصيل SignalR
public class OrderNotifier
{
    private readonly IHubContext<OrderHub> _hub;       // بيسمحلنا نبعت للمتصفحات من خارج الـ Hub
    private readonly ILogger<OrderNotifier> _logger;   // للتسجيل

    public OrderNotifier(IHubContext<OrderHub> hub, ILogger<OrderNotifier> logger)
    {
        _hub = hub;         // نخزن الـ Hub Context
        _logger = logger;   // ونخزن الـ Logger
    }

    // إشعار للعميل صاحب الطلب إن حالة طلبه اتغيرت
    public async Task NotifyStatusChangedAsync(OrderDto order)
    {
        try
        {
            await _hub.Clients.User(order.UserId).SendAsync(HubEvents.OrderStatusChanged, new
            {
                orderId = order.Id,                       // رقم الطلب
                orderNumber = order.OrderNumber,          // الرقم المقروء
                status = order.Status.ToString(),         // اسم الحالة
                statusText = order.Status.ToMessage()     // النص المقروء
            });
        }
        catch (Exception ex) // الإشعار مش أساسي، فلو فشل منكسرش العملية الأصلية
        {
            _logger.LogWarning(ex, "Could not send status notification for order {OrderId}", order.Id);
        }
    }

    // إشعار للأدمن والموظفين إن في طلب جديد جاهز للتجهيز
    public async Task NotifyNewOrderAsync(OrderDto order)
    {
        try
        {
            await _hub.Clients.Group(OrderHub.StaffGroup).SendAsync(HubEvents.NewOrder, new
            {
                orderId = order.Id,
                orderNumber = order.OrderNumber,
                total = order.Total
            });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not send new-order notification for order {OrderId}", order.Id);
        }
    }
}