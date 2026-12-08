using Restaurant.Application.DTOs; // عشان الـ DTOs
using Restaurant.Domain.Entities;  // عشان الـ Entities
using Riok.Mapperly.Abstractions;  // عشان [Mapper] وباقي الـ Attributes

namespace Restaurant.Application.Mappings; // مساحة اسم الـ Mappings

// [Mapper] بتقول لـ Mapperly: ولّد كود الميثودات الـ partial دي وقت الـ Compile
// static partial: الكلاس static عشان نستخدمه كـ Extension Methods من غير ما نعمل Object منه
[Mapper]
public static partial class ApplicationMapper
{
    // ============ MenuItem ============

    // تحويل DTO لـ Entity جديد (للإضافة). بنتجاهل الحقول اللي مش جاية من الـ DTO ولا المفروض تتملى منه
    [MapperIgnoreTarget(nameof(MenuItem.Id))]        // الـ Id بيتولد من الداتابيز
    [MapperIgnoreTarget(nameof(MenuItem.Category))]  // الـ Navigation بيتربط بالـ CategoryId
    [MapperIgnoreTarget(nameof(MenuItem.Reviews))]   // التقييمات مش بتيجي من فورم الأدمن
    [MapperIgnoreTarget(nameof(MenuItem.Favorites))] // المفضلة كذلك
    [MapperIgnoreTarget(nameof(MenuItem.CreatedAt))] // بيتحط تلقائي في BaseEntity
    [MapperIgnoreTarget(nameof(MenuItem.UpdatedAt))] // بيتحدث تلقائي في AppDbContext
    [MapperIgnoreTarget(nameof(MenuItem.IsDeleted))] // الحذف المنطقي مش من الفورم
    public static partial MenuItem ToEntity(this CreateMenuItemDto dto); // this = Extension Method: dto.ToEntity()

    // تحديث Entity موجود بقيم الـ DTO. [MappingTarget] بتقول إن الباراميتر ده هو اللي هيتعدّل (مش هيتعمل Object جديد)
    [MapperIgnoreTarget(nameof(MenuItem.Id))]
    [MapperIgnoreTarget(nameof(MenuItem.Category))]
    [MapperIgnoreTarget(nameof(MenuItem.Reviews))]
    [MapperIgnoreTarget(nameof(MenuItem.Favorites))]
    [MapperIgnoreTarget(nameof(MenuItem.CreatedAt))]
    [MapperIgnoreTarget(nameof(MenuItem.UpdatedAt))]
    [MapperIgnoreTarget(nameof(MenuItem.IsDeleted))]
    public static partial void UpdateEntity(this CreateMenuItemDto dto, [MappingTarget] MenuItem entity);

    // تحويل Entity لـ DTO بتاع التعديل (عشان نملا فورم التعديل). كل حقول الـ DTO موجودة في الـ Entity فمفيش Ignore
    public static partial CreateMenuItemDto ToEditDto(this MenuItem item);

    // ============ Category ============

    // تحويل DTO لـ Entity جديد (إضافة تصنيف). ItemsCount موجودة في الـ DTO بس، فبتتجاهل تلقائي
    [MapperIgnoreTarget(nameof(Category.Id))]
    [MapperIgnoreTarget(nameof(Category.MenuItems))]
    [MapperIgnoreTarget(nameof(Category.CreatedAt))]
    [MapperIgnoreTarget(nameof(Category.UpdatedAt))]
    [MapperIgnoreTarget(nameof(Category.IsDeleted))]
    public static partial Category ToEntity(this CategoryDto dto);

    // تحديث تصنيف موجود
    [MapperIgnoreTarget(nameof(Category.Id))]
    [MapperIgnoreTarget(nameof(Category.MenuItems))]
    [MapperIgnoreTarget(nameof(Category.CreatedAt))]
    [MapperIgnoreTarget(nameof(Category.UpdatedAt))]
    [MapperIgnoreTarget(nameof(Category.IsDeleted))]
    public static partial void UpdateEntity(this CategoryDto dto, [MappingTarget] Category entity);

    // ============ Order ============

    // الطلب لـ DTO. كل حقول OrderDto موجودة في Order، فمفيش Ignore
    public static partial OrderDto ToDto(this Order order);

    // سطر الطلب لـ DTO
    public static partial OrderItemDto ToDto(this OrderItem item);

    // Projection: بتتحول لـ SQL (SELECT للأعمدة المطلوبة بس) بدل ما نجيب الـ Entities كاملة
    public static partial IQueryable<OrderDto> ProjectToDto(this IQueryable<Order> query);

    // ============ PromoCode ============

    public static partial PromoCodeDto ToDto(this PromoCode promo); // الكود لـ DTO

    // DTO لـ Entity جديد، وبنتجاهل UsedCount لأنه بيبدأ من صفر ومش من الفورم
    [MapperIgnoreTarget(nameof(PromoCode.Id))]
    [MapperIgnoreTarget(nameof(PromoCode.UsedCount))]
    [MapperIgnoreTarget(nameof(PromoCode.CreatedAt))]
    [MapperIgnoreTarget(nameof(PromoCode.UpdatedAt))]
    [MapperIgnoreTarget(nameof(PromoCode.IsDeleted))]
    public static partial PromoCode ToEntity(this PromoCodeDto dto);

    // تحديث كود موجود، ومش بنلمس UsedCount عشان الأدمن ميصفّرش العداد بالغلط
    [MapperIgnoreTarget(nameof(PromoCode.Id))]
    [MapperIgnoreTarget(nameof(PromoCode.UsedCount))]
    [MapperIgnoreTarget(nameof(PromoCode.CreatedAt))]
    [MapperIgnoreTarget(nameof(PromoCode.UpdatedAt))]
    [MapperIgnoreTarget(nameof(PromoCode.IsDeleted))]
    public static partial void UpdateEntity(this PromoCodeDto dto, [MappingTarget] PromoCode entity);

    // ============ Reservation ============

    // TableNumber مش موجودة في Reservation مباشرة، فبنقول لـ Mapperly ياخدها من Table.Number
    [MapProperty("Table.Number", nameof(ReservationDto.TableNumber))]
    public static partial ReservationDto ToDto(this Reservation reservation);

    // نفس الكلام بس للـ Projection (SELECT مع Join على الطاولة)
    [MapProperty("Table.Number", nameof(ReservationDto.TableNumber))]
    public static partial IQueryable<ReservationDto> ProjectToDto(this IQueryable<Reservation> query);

    // ============ Table ============

    public static partial TableDto ToDto(this Table table); // الطاولة لـ DTO

    // DTO لـ Entity جديد
    [MapperIgnoreTarget(nameof(Table.Id))]
    [MapperIgnoreTarget(nameof(Table.Reservations))]
    [MapperIgnoreTarget(nameof(Table.CreatedAt))]
    [MapperIgnoreTarget(nameof(Table.UpdatedAt))]
    [MapperIgnoreTarget(nameof(Table.IsDeleted))]
    public static partial Table ToEntity(this TableDto dto);

    // تحديث طاولة موجودة
    [MapperIgnoreTarget(nameof(Table.Id))]
    [MapperIgnoreTarget(nameof(Table.Reservations))]
    [MapperIgnoreTarget(nameof(Table.CreatedAt))]
    [MapperIgnoreTarget(nameof(Table.UpdatedAt))]
    [MapperIgnoreTarget(nameof(Table.IsDeleted))]



    public static partial void UpdateEntity(this TableDto dto, [MappingTarget] Table entity);

    // ============ Review ============

    public static partial ReviewDto ToDto(this Review review); // التقييم لـ DTO، كل الحقول موجودة فمفيش Ignore

    public static partial IQueryable<ReviewDto> ProjectToDto(this IQueryable<Review> query); // Projection للتقييمات


}