using Restaurant.Application.Common; // عشان Result وPagedList
using Restaurant.Application.DTOs;   // عشان DTOs
using Restaurant.Domain.Enums;       // عشان OrderStatus

namespace Restaurant.Application.Interfaces.Services; // مساحة اسم عقود الـ Services

public interface IOrderService // عقد التعامل مع الطلبات
{
    Task<Result<OrderDto>> CreateOrderAsync(string userId, CreateOrderDto dto); // أنشئ طلب من سلة المستخدم

    Task<OrderDto> GetByIdAsync(int orderId); // تفاصيل طلب، وبترمي NotFoundException لو مش موجود

    Task<IReadOnlyList<OrderDto>> GetUserOrdersAsync(string userId); // تاريخ طلبات عميل

    Task<PagedList<OrderDto>> GetAllOrdersAsync(OrderStatus? status, int pageNumber, int pageSize); // كل الطلبات للأدمن مع فلتر الحالة

    Task<Result<OrderDto>> UpdateStatusAsync(int orderId, OrderStatus newStatus); // غيّر الحالة وارجع الطلب (محتاجينه لإشعار SignalR)

    Task<Result> CancelOrderAsync(int orderId, string userId); // العميل يلغي طلبه (بس لو لسه Pending)

    Task<Result> MarkAsPaidAsync(int orderId, string? stripeSessionId = null); // علّم الطلب إنه اتدفع بعد نجاح Stripe

    Task<Result> MarkPaymentFailedAsync(int orderId); // علّم الدفع إنه فشل

    Task<Result> MarkAsRefundedAsync(int orderId); // علّم الطلب إنه اتسترجعت فلوسه
}