using Microsoft.AspNetCore.Authorization;            // عشان [Authorize]
using Microsoft.AspNetCore.Mvc;                      // عشان IActionResult
using Restaurant.Application.Common;                 // عشان Result
using Restaurant.Application.DTOs;                   // عشان OrderDto
using Restaurant.Application.Interfaces.Services;    // عشان IOrderService وIPaymentService
using Restaurant.Domain.Enums;                       // عشان OrderStatus وPaymentMethod وPaymentStatus
using Restaurant.Infrastructure.Identity;            // عشان ApplicationRole.Names
using Restaurant.Web.Extensions;                     // عشان ToLabel
using Restaurant.Web.Hubs;                           // عشان OrderNotifier
using Restaurant.Web.ViewModels.Admin;               // عشان AdminOrdersViewModel

namespace Restaurant.Web.Areas.Admin.Controllers; // مساحة اسم الـ Controllers بتاعة الأدمن

public class OrdersController : AdminControllerBase // أدمن وموظف
{
    private const int PageSize = 15; // عدد الطلبات في الصفحة

    private readonly IOrderService _orderService;   // الطلبات
    private readonly IPaymentService _payments;     // الاسترجاع من Stripe
    private readonly OrderNotifier _notifier;       // إشعارات SignalR

    public OrdersController(IOrderService orderService, IPaymentService payments, OrderNotifier notifier)
    {
        _orderService = orderService; // الـ DI بيحقن الخدمات
        _payments = payments;
        _notifier = notifier;
    }

    // بترجع الفلوس للعميل (Stripe) وتعلّم الطلب إنه اتسترجع. بتتنادى بعد الإلغاء
    private async Task<Result> RefundAsync(OrderDto order)
    {
        if (order.PaymentMethod != PaymentMethod.Stripe || order.PaymentStatus != PaymentStatus.Paid)
            return Result.Failure("This order has no card payment to refund.");

        if (string.IsNullOrEmpty(order.StripeSessionId)) // مفيش مرجع دفع نسترجع بيه
            return Result.Failure("The payment reference is missing. Refund it from the Stripe dashboard.");

        var refund = await _payments.RefundAsync(order.StripeSessionId); // نكلم Stripe
        if (!refund.IsSuccess) return refund;                            // فشل، نرجّع السبب

        return await _orderService.MarkAsRefundedAsync(order.Id);       // الفلوس رجعت، نعلّم الطلب
    }

    // GET: /Admin/Orders?status=Pending&page=2
    public async Task<IActionResult> Index(OrderStatus? status, int page = 1)
    {
        page = Math.Max(1, page); // الصفحة مينفعش تكون صفر أو سالب

        var orders = await _orderService.GetAllOrdersAsync(status, page, PageSize);

        if (orders.TotalPages > 0 && page > orders.TotalPages) // صفحة أكبر من آخر صفحة
            return RedirectToAction(nameof(Index), new { status, page = orders.TotalPages });

        return View(new AdminOrdersViewModel { Orders = orders, Status = status });
    }

    // GET: /Admin/Orders/Details/5
    public async Task<IActionResult> Details(int id)
        => View(await _orderService.GetByIdAsync(id)); // بترمي NotFoundException لو مش موجود

    // POST: /Admin/Orders/UpdateStatus
    [HttpPost]
    public async Task<IActionResult> UpdateStatus(int id, OrderStatus status)
    {
        var result = await _orderService.UpdateStatusAsync(id, status); // الـ Service بتتحقق من الانتقال المسموح
        if (!result.IsSuccess)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Details), new { id });
        }

        var order = result.Data!;
        await _notifier.NotifyStatusChangedAsync(order); // العميل يشوف التغيير لحظياً في صفحة طلبه

        var message = $"Order {order.OrderNumber} is now {status.ToLabel().ToLowerInvariant()}.";

        // لو الطلب اتلغى وهو مدفوع بالكارت
        if (status == OrderStatus.Cancelled && order.PaymentMethod == PaymentMethod.Stripe && order.PaymentStatus == PaymentStatus.Paid)
        {
            if (User.IsInRole(ApplicationRole.Names.Admin)) // الأدمن بس يقدر يرجّع فلوس
            {
                var refund = await RefundAsync(order);
                if (refund.IsSuccess)
                    message += " The card payment was refunded.";
                else
                {
                    TempData["Error"] = $"{message} The refund failed: {refund.Error} You can retry it from this page.";
                    return RedirectToAction(nameof(Details), new { id });
                }
            }
            else
            {
                message += " It was paid by card, so an admin needs to refund it.";
            }
        }

        TempData["Success"] = message;
        return RedirectToAction(nameof(Details), new { id });
    }

    // POST: /Admin/Orders/Refund، إعادة محاولة الاسترجاع (أدمن بس)
    [HttpPost]
    [Authorize(Roles = AdminRoles.AdminOnly)]
    public async Task<IActionResult> Refund(int id)
    {
        var order = await _orderService.GetByIdAsync(id);

        if (order.Status != OrderStatus.Cancelled) // مبنسترجعش طلب لسه شغال
        {
            TempData["Error"] = "Cancel the order before refunding it.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var refund = await RefundAsync(order);
        TempData[refund.IsSuccess ? "Success" : "Error"] = refund.IsSuccess ? "The card payment was refunded." : refund.Error;
        return RedirectToAction(nameof(Details), new { id });
    }
}