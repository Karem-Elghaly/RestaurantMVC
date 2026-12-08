using Microsoft.EntityFrameworkCore;                   // عشان Include وProjectToDto وToListAsync
using Restaurant.Application.Common;                   // عشان Result وPagedList وNotFoundException
using Restaurant.Application.DTOs;                     // عشان الـ DTOs
using Restaurant.Application.Interfaces.Repositories;  // عشان IUnitOfWork
using Restaurant.Application.Interfaces.Services;      // عشان IOrderService وIPromoCodeService
using Restaurant.Application.Mappings;                 // عشان ApplicationMapper
using Restaurant.Domain.Entities;                      // عشان Order وOrderItem
using Restaurant.Domain.Enums;                         // عشان OrderStatus وPaymentStatus وPaymentMethod

namespace Restaurant.Application.Services; // مساحة اسم الـ Services

public class OrderService : IOrderService // بينفذ عقد الطلبات
{
    // آلة الحالات (State Machine): كل حالة وإيه الحالات المسموح ننتقلها لها
    private static readonly Dictionary<OrderStatus, OrderStatus[]> AllowedTransitions = new()
    {
        [OrderStatus.Pending] = new[] { OrderStatus.Preparing, OrderStatus.Cancelled },        // مستني: يتجهز أو يتلغي
        [OrderStatus.Preparing] = new[] { OrderStatus.OutForDelivery, OrderStatus.Cancelled }, // بيتجهز: يخرج أو يتلغي
        [OrderStatus.OutForDelivery] = new[] { OrderStatus.Delivered, OrderStatus.Cancelled }, // خرج: يوصل أو يتلغي
        [OrderStatus.Delivered] = Array.Empty<OrderStatus>(),                                  // وصل: حالة نهائية
        [OrderStatus.Cancelled] = Array.Empty<OrderStatus>()                                   // اتلغى: حالة نهائية
    };

    private readonly IUnitOfWork _uow;               // الـ Unit of Work
    private readonly IPromoCodeService _promoService; // للتحقق من كود الخصم

    public OrderService(IUnitOfWork uow, IPromoCodeService promoService)
    {
        _uow = uow;                   // نخزن الـ Unit of Work
        _promoService = promoService; // ونخزن خدمة الأكواد
    }

    // رقم طلب مقروء: ORD + التاريخ + 6 حروف عشوائية. الـ Index الفريد في الداتابيز بيحمينا من التكرار
    private static string GenerateOrderNumber()
        => $"ORD-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

    public async Task<Result<OrderDto>> CreateOrderAsync(string userId, CreateOrderDto dto)
    {
        // 1) نجيب سلة المستخدم بعناصرها وأصنافها
        var cart = await _uow.Carts.Query()
            .Include(c => c.Items)
            .ThenInclude(i => i.MenuItem)
            .FirstOrDefaultAsync(c => c.UserId == userId);

        if (cart is null || cart.Items.Count == 0) // السلة فاضية
            return Result<OrderDto>.Failure("Your cart is empty.");

        // 2) نتأكد إن كل الأصناف لسه متاحة (ممكن الأدمن يوقف صنف بعد ما العميل ضافه)
        var unavailable = cart.Items.FirstOrDefault(i => !i.MenuItem.IsAvailable);
        if (unavailable is not null)
            return Result<OrderDto>.Failure(
                $"'{unavailable.MenuItem.Name}' is no longer available. Please remove it from your cart.");

        // 3) نحسب المجموع من أسعار الداتابيز الحالية، ومش من أي رقم جاي من المتصفح (عشان محدش يتلاعب بالسعر)
        var subTotal = cart.Items.Sum(i => i.Quantity * i.MenuItem.Price);

        // 4) كود الخصم (اختياري)
        int? promoCodeId = null; // رقم الكود المستخدم
        var discount = 0m;       // قيمة الخصم

        if (!string.IsNullOrWhiteSpace(dto.PromoCode))
        {
            var promo = await _promoService.ValidateAsync(dto.PromoCode, subTotal);
            if (!promo.IsSuccess) return Result<OrderDto>.Failure(promo.Error!); // الكود مش صالح

            promoCodeId = promo.Data!.PromoCodeId;  // نخزن رقمه
            discount = promo.Data.DiscountAmount;   // وقيمة الخصم
        }

        // 5) نبني الطلب بـ Snapshot لأسماء وأسعار الأصناف وقت الطلب
        var order = new Order
        {
            OrderNumber = GenerateOrderNumber(),                // رقم الطلب
            UserId = userId,                                    // صاحب الطلب
            Status = OrderStatus.Pending,                       // بيبدأ Pending
            PaymentMethod = dto.PaymentMethod,                  // كاش أو Stripe
            PaymentStatus = PaymentStatus.Pending,              // لسه مدفعش (حتى الكاش بيتدفع عند الاستلام)
            DeliveryAddress = dto.DeliveryAddress.Trim(),       // العنوان
            PhoneNumber = dto.PhoneNumber.Trim(),               // الموبايل
            Notes = dto.Notes?.Trim(),                          // الملاحظات
            SubTotal = subTotal,                                // قبل الخصم
            DiscountAmount = discount,                          // الخصم
            Total = Math.Max(0, subTotal - discount),           // النهائي، ومينزلش عن صفر
            PromoCodeId = promoCodeId,                          // الكود المستخدم
            Items = cart.Items.Select(i => new OrderItem
            {
                MenuItemId = i.MenuItemId,                      // رقم الصنف
                ItemName = i.MenuItem.Name,                     // الاسم وقت الطلب
                UnitPrice = i.MenuItem.Price,                   // السعر وقت الطلب
                Quantity = i.Quantity                           // الكمية
            }).ToList()
        };

        await _uow.Orders.AddAsync(order); // نضيف الطلب

        // 6) نزوّد عداد استخدام الكود
        if (promoCodeId.HasValue)
        {
            var promoEntity = await _uow.PromoCodes.GetByIdAsync(promoCodeId.Value);
            if (promoEntity is not null)
            {
                promoEntity.UsedCount++;               // زوّد العداد
                _uow.PromoCodes.Update(promoEntity);
            }
        }

        // 7) نفضّي السلة
        foreach (var item in cart.Items.ToList())
            _uow.CartItems.Remove(item);

        // 8) SaveChanges واحدة بتنفذ (إنشاء الطلب + سطوره + تحديث الكود + تفضية السلة) كوحدة واحدة
        //    EF Core بيغلفها في Transaction تلقائي، فيا الكل يتحفظ يا ولا حاجة
        await _uow.SaveChangesAsync();

        return Result<OrderDto>.Success(order.ToDto()); // نرجع الطلب كـ DTO
    }

    public async Task<OrderDto> GetByIdAsync(int orderId)
    {
        var order = await _uow.Orders.Query()
            .AsNoTracking()
            .Where(o => o.Id == orderId)
            .ProjectToDto()                  // Mapperly بيولد الـ SELECT مع السطور
            .FirstOrDefaultAsync();

        // ملحوظة أمان: الـ Controller لازم يتأكد إن order.UserId هو المستخدم الحالي (أو إنه Admin)
        return order ?? throw new NotFoundException(nameof(Order), orderId);
    }

    public async Task<IReadOnlyList<OrderDto>> GetUserOrdersAsync(string userId)
        => await _uow.Orders.Query()
            .AsNoTracking()
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.CreatedAt) // الأحدث أول
            .ProjectToDto()
            .ToListAsync();

    public async Task<PagedList<OrderDto>> GetAllOrdersAsync(OrderStatus? status, int pageNumber, int pageSize)
    {
        pageNumber = Math.Max(1, pageNumber);   // الصفحة مينزلش عن 1
        pageSize = Math.Clamp(pageSize, 1, 50); // حجم الصفحة بين 1 و50

        var query = _uow.Orders.Query().AsNoTracking();

        if (status.HasValue)                                  // فلتر الحالة (اختياري)
            query = query.Where(o => o.Status == status.Value);

        var total = await query.CountAsync(); // العدد الكلي

        var items = await query
            .OrderByDescending(o => o.CreatedAt)
            .ThenByDescending(o => o.Id)        // ترتيب ثانوي ثابت للـ Pagination
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ProjectToDto()
            .ToListAsync();

        return new PagedList<OrderDto>(items, total, pageNumber, pageSize);
    }

    public async Task<Result<OrderDto>> UpdateStatusAsync(int orderId, OrderStatus newStatus)
    {
        var order = await _uow.Orders.Query()
            .Include(o => o.Items)               // محتاجين السطور عشان نرجع OrderDto كامل
            .FirstOrDefaultAsync(o => o.Id == orderId);

        if (order is null) return Result<OrderDto>.Failure("Order not found.");

        if (!AllowedTransitions[order.Status].Contains(newStatus)) // الانتقال مسموح؟
            return Result<OrderDto>.Failure($"Cannot change the order from {order.Status} to {newStatus}.");

        // الطلب بالدفع الأونلاين لازم يتدفع الأول قبل ما المطبخ يبدأ (إلا لو بنلغيه)
        if (order.PaymentMethod == PaymentMethod.Stripe
            && order.PaymentStatus != PaymentStatus.Paid
            && newStatus != OrderStatus.Cancelled)
            return Result<OrderDto>.Failure("This order must be paid online before it can be processed.");

        order.Status = newStatus; // غيّر الحالة

        // لما طلب الكاش يتسلّم يبقى اتدفع
        if (newStatus == OrderStatus.Delivered && order.PaymentMethod == PaymentMethod.CashOnDelivery)
            order.PaymentStatus = PaymentStatus.Paid;

        _uow.Orders.Update(order);
        await _uow.SaveChangesAsync();

        return Result<OrderDto>.Success(order.ToDto()); // الـ Controller هيستخدم الـ DTO ده لإشعار SignalR
    }

    public async Task<Result> CancelOrderAsync(int orderId, string userId)
    {
        // بنفلتر بـ UserId كمان، فالعميل مايقدرش يلغي طلب حد تاني
        var order = await _uow.Orders.FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == userId);
        if (order is null) return Result.Failure("Order not found.");

        if (order.Status != OrderStatus.Pending) // العميل يلغي بس قبل ما المطبخ يبدأ
            return Result.Failure("Only pending orders can be cancelled.");

        // الطلب المدفوع أونلاين محتاج استرجاع فلوس، وده هيتم بالتواصل مع المطعم
        if (order.PaymentMethod == PaymentMethod.Stripe && order.PaymentStatus == PaymentStatus.Paid)
            return Result.Failure("This order was paid online. Please contact the restaurant to cancel it.");

        order.Status = OrderStatus.Cancelled;
        _uow.Orders.Update(order);
        await _uow.SaveChangesAsync();
        return Result.Success();
    }

    public async Task<Result> MarkAsPaidAsync(int orderId, string? stripeSessionId = null)
    {
        var order = await _uow.Orders.GetByIdAsync(orderId);
        if (order is null) return Result.Failure("Order not found.");

        // Idempotent: لو اتعلّم مدفوع قبل كده نرجع نجاح من غير ما نعمل حاجة (Stripe ممكن يبعت الـ Webhook أكتر من مرة)
        if (order.PaymentStatus == PaymentStatus.Paid) return Result.Success();

        if (order.Status == OrderStatus.Cancelled)
            return Result.Failure("The order was cancelled before payment completed.");

        order.PaymentStatus = PaymentStatus.Paid;
        if (stripeSessionId is not null) order.StripeSessionId = stripeSessionId; // نحفظ معرف الجلسة

        _uow.Orders.Update(order);
        await _uow.SaveChangesAsync();
        return Result.Success();
    }

    public async Task<Result> MarkPaymentFailedAsync(int orderId)
    {
        var order = await _uow.Orders.GetByIdAsync(orderId);
        if (order is null) return Result.Failure("Order not found.");

        if (order.PaymentStatus == PaymentStatus.Pending) // منغيّرش حاجة اتدفعت فعلاً
        {
            order.PaymentStatus = PaymentStatus.Failed;
            _uow.Orders.Update(order);
            await _uow.SaveChangesAsync();
        }

        return Result.Success();
    }

    public async Task<Result> MarkAsRefundedAsync(int orderId)
    {
        var order = await _uow.Orders.GetByIdAsync(orderId); // نجيب الطلب
        if (order is null) return Result.Failure("Order not found.");

        if (order.PaymentStatus == PaymentStatus.Refunded) return Result.Success(); // اتسترجع قبل كده، فمفيش حاجة نعملها

        if (order.PaymentStatus != PaymentStatus.Paid) // مينفعش نسترجع حاجة مادفعتش
            return Result.Failure("Only paid orders can be refunded.");

        order.PaymentStatus = PaymentStatus.Refunded; // نعلّم الدفع إنه اتسترجع
        _uow.Orders.Update(order);
        await _uow.SaveChangesAsync();

        return Result.Success();
    }
}