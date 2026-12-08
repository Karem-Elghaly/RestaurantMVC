using Restaurant.Application.Common; // عشان PagedList
using Restaurant.Application.DTOs;   // عشان OrderDto
using Restaurant.Domain.Enums;       // عشان OrderStatus

namespace Restaurant.Web.ViewModels.Admin; // مساحة اسم الـ ViewModels بتاعة الأدمن

public class AdminOrdersViewModel // بيانات قائمة الطلبات
{
    public PagedList<OrderDto> Orders { get; set; } = null!; // طلبات الصفحة الحالية
    public OrderStatus? Status { get; set; }                 // الفلتر الحالي (null = الكل)
}