using Restaurant.Application.Common; // عشان Result
using Restaurant.Application.DTOs;   // عشان DTOs
using Restaurant.Domain.Enums;       // عشان ReservationStatus

namespace Restaurant.Application.Interfaces.Services; // مساحة اسم عقود الـ Services

public interface IReservationService // عقد التعامل مع الحجوزات والطاولات
{
    Task<Result<ReservationDto>> CreateAsync(string userId, CreateReservationDto dto); // احجز: الـ Service بتختار أنسب طاولة فاضية

    Task<bool> IsAvailableAsync(DateTime date, int guestsCount); // في طاولة فاضية في الموعد ده؟

    Task<IReadOnlyList<ReservationDto>> GetUserReservationsAsync(string userId); // حجوزات عميل

    Task<IReadOnlyList<ReservationDto>> GetAllAsync(ReservationStatus? status); // كل الحجوزات للأدمن مع فلتر

    Task<Result> UpdateStatusAsync(int reservationId, ReservationStatus newStatus); // الأدمن يقبل أو يرفض

    Task<Result> CancelAsync(int reservationId, string userId); // العميل يلغي حجزه

    // إدارة الطاولات (للأدمن)
    Task<IReadOnlyList<TableDto>> GetTablesAsync(); // كل الطاولات

    Task<Result<int>> SaveTableAsync(TableDto dto); // إضافة (Id=0) أو تعديل طاولة

    Task<Result> DeleteTableAsync(int id); // حذف طاولة (بيفشل لو عليها حجوزات جاية)
}