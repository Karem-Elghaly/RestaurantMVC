
using Microsoft.EntityFrameworkCore;
using Restaurant.Application.Common;
using Restaurant.Application.DTOs;
using Restaurant.Application.Interfaces.Repositories;
using Restaurant.Application.Interfaces.Services;
using Restaurant.Application.Mappings;
using Restaurant.Domain.Entities;
using Restaurant.Domain.Enums;

namespace Restaurant.Application.Services;

public class ReservationService : IReservationService
{
    private const int SlotHours = 2;
    private const int OpeningHour = 12;
    private const int LastSlotHour = 22;
    private const int MinLeadHours = 1;
    private const int MaxDaysAhead = 60;

    // أقصى عدد حجوزات قادمة نشطة لكل مستخدم
    private const int MaxActiveBookingsPerUser = 3;

    // الحالات اللي بتحجز الطاولة فعلاً
    private static readonly ReservationStatus[] ActiveStatuses =
        { ReservationStatus.Pending, ReservationStatus.Confirmed };

    // الانتقالات المسموحة بين حالات الحجز
    private static readonly Dictionary<ReservationStatus, ReservationStatus[]> AllowedTransitions = new()
    {
        [ReservationStatus.Pending] = new[] { ReservationStatus.Confirmed, ReservationStatus.Rejected },
        [ReservationStatus.Confirmed] = new[] { ReservationStatus.Cancelled },
        [ReservationStatus.Rejected] = Array.Empty<ReservationStatus>(),
        [ReservationStatus.Cancelled] = Array.Empty<ReservationStatus>()
    };

    private readonly IUnitOfWork _uow;

    public ReservationService(IUnitOfWork uow) => _uow = uow;

    // بنشيل الثواني عشان الموعد يبقى دقيق للدقيقة
    private static DateTime Normalize(DateTime d) =>
        new(d.Year, d.Month, d.Day, d.Hour, d.Minute, 0);

    // قواعد الوقت
    private static string? ValidateSlot(DateTime date)
    {
        var now = RestaurantClock.Now;

        if (date < now.AddHours(MinLeadHours))
            return "Reservations must be made at least 1 hour in advance.";

        if (date > now.AddDays(MaxDaysAhead))
            return $"Reservations can be made up to {MaxDaysAhead} days ahead.";

        if (date.TimeOfDay < TimeSpan.FromHours(OpeningHour) ||
            date.TimeOfDay > TimeSpan.FromHours(LastSlotHour))
            return $"We accept reservations between {OpeningHour}:00 and {LastSlotHour}:00.";

        return null;
    }

    // بتدور على أصغر طاولة مناسبة وفاضية في الموعد ده
    private async Task<Table?> FindAvailableTableAsync(DateTime date, int guests)
    {
        var windowStart = date.AddHours(-SlotHours);
        var windowEnd = date.AddHours(SlotHours);

        return await _uow.Tables.Query()
            .Where(t => t.IsActive && t.Capacity >= guests)
            .Where(t => !t.Reservations.Any(r =>
                ActiveStatuses.Contains(r.Status)
                && r.ReservationDate > windowStart
                && r.ReservationDate < windowEnd))
            .OrderBy(t => t.Capacity)
            .ThenBy(t => t.Number)
            .FirstOrDefaultAsync();
    }

    public async Task<Result<ReservationDto>> CreateAsync(
        string userId,
        CreateReservationDto dto)
    {
        var date = Normalize(dto.ReservationDate);

        var slotError = ValidateSlot(date);
        if (slotError is not null)
            return Result<ReservationDto>.Failure(slotError);

        // الحد الأقصى للحجوزات القادمة النشطة لكل مستخدم
        var now = RestaurantClock.Now;

        var activeBookingsCount = await _uow.Reservations.Query()
            .CountAsync(r =>
                r.UserId == userId
                && ActiveStatuses.Contains(r.Status)
                && r.ReservationDate > now);

        if (activeBookingsCount >= MaxActiveBookingsPerUser)
        {
            return Result<ReservationDto>.Failure(
                $"You can have up to {MaxActiveBookingsPerUser} upcoming active reservations at a time.");
        }

        var windowStart = date.AddHours(-SlotHours);
        var windowEnd = date.AddHours(SlotHours);

        // العميل ميحجزش مرتين في نفس الوقت تقريباً
        var hasOverlap = await _uow.Reservations.AnyAsync(r =>
            r.UserId == userId
            && ActiveStatuses.Contains(r.Status)
            && r.ReservationDate > windowStart
            && r.ReservationDate < windowEnd);

        if (hasOverlap)
            return Result<ReservationDto>.Failure(
                "You already have a reservation around this time.");

        var table = await FindAvailableTableAsync(date, dto.GuestsCount);

        if (table is null)
            return Result<ReservationDto>.Failure(
                "No table is available at this time. Please try another time.");

        var reservation = new Reservation
        {
            UserId = userId,
            CustomerName = dto.CustomerName.Trim(),
            PhoneNumber = dto.PhoneNumber.Trim(),
            TableId = table.Id,
            Table = table,
            ReservationDate = date,
            GuestsCount = dto.GuestsCount,
            SpecialRequest = dto.SpecialRequest?.Trim(),
            Status = ReservationStatus.Pending
        };

        await _uow.Reservations.AddAsync(reservation);
        await _uow.SaveChangesAsync();

        return Result<ReservationDto>.Success(reservation.ToDto());
    }

    public async Task<bool> IsAvailableAsync(DateTime date, int guestsCount)
    {
        var normalized = Normalize(date);

        if (ValidateSlot(normalized) is not null)
            return false;

        return await FindAvailableTableAsync(normalized, guestsCount) is not null;
    }

    public async Task<IReadOnlyList<ReservationDto>> GetUserReservationsAsync(string userId)
        => await _uow.Reservations.Query()
            .AsNoTracking()
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.ReservationDate)
            .ProjectToDto()
            .ToListAsync();

    public async Task<IReadOnlyList<ReservationDto>> GetAllAsync(
        ReservationStatus? status)
    {
        var query = _uow.Reservations.Query().AsNoTracking();

        if (status.HasValue)
            query = query.Where(r => r.Status == status.Value);

        return await query
            .OrderByDescending(r => r.ReservationDate)
            .ProjectToDto()
            .ToListAsync();
    }

    public async Task<Result> UpdateStatusAsync(
        int reservationId,
        ReservationStatus newStatus)
    {
        var reservation = await _uow.Reservations.GetByIdAsync(reservationId);

        if (reservation is null)
            return Result.Failure("Reservation not found.");

        if (!AllowedTransitions.TryGetValue(reservation.Status, out var allowedStatuses)
            || !allowedStatuses.Contains(newStatus))
        {
            return Result.Failure(
                $"Cannot change a {reservation.Status} reservation to {newStatus}.");
        }

        reservation.Status = newStatus;

        _uow.Reservations.Update(reservation);
        await _uow.SaveChangesAsync();

        return Result.Success();
    }

    public async Task<Result> CancelAsync(int reservationId, string userId)
    {
        // العميل مايقدرش يلغي حجز حد تاني
        var reservation = await _uow.Reservations.FirstOrDefaultAsync(
            r => r.Id == reservationId && r.UserId == userId);

        if (reservation is null)
            return Result.Failure("Reservation not found.");

        if (!ActiveStatuses.Contains(reservation.Status))
            return Result.Failure("This reservation is already closed.");

        if (reservation.ReservationDate <= RestaurantClock.Now)
            return Result.Failure(
                "You cannot cancel a reservation that has already started.");

        reservation.Status = ReservationStatus.Cancelled;

        _uow.Reservations.Update(reservation);
        await _uow.SaveChangesAsync();

        return Result.Success();
    }

    // ================= إدارة الطاولات (للأدمن) =================

    public async Task<IReadOnlyList<TableDto>> GetTablesAsync()
    {
        var tables = await _uow.Tables.Query()
            .AsNoTracking()
            .OrderBy(t => t.Number)
            .ToListAsync();

        return tables.Select(t => t.ToDto()).ToList();
    }

    public async Task<Result<int>> SaveTableAsync(TableDto dto)
    {
        // رقم الطاولة ميتكررش
        if (await _uow.Tables.AnyAsync(t =>
                t.Number == dto.Number && t.Id != dto.Id))
        {
            return Result<int>.Failure(
                "A table with this number already exists.");
        }

        if (dto.Id == 0)
        {
            var entity = dto.ToEntity();

            await _uow.Tables.AddAsync(entity);
            await _uow.SaveChangesAsync();

            return Result<int>.Success(entity.Id);
        }

        var existing = await _uow.Tables.GetByIdAsync(dto.Id);

        if (existing is null)
            return Result<int>.Failure("Table not found.");

        dto.UpdateEntity(existing);

        _uow.Tables.Update(existing);
        await _uow.SaveChangesAsync();

        return Result<int>.Success(existing.Id);
    }

    public async Task<Result> DeleteTableAsync(int id)
    {
        var table = await _uow.Tables.GetByIdAsync(id);

        if (table is null)
            return Result.Failure("Table not found.");

        var now = RestaurantClock.Now;

        // منحذفش طاولة عليها حجوزات جاية
        var hasUpcoming = await _uow.Reservations.AnyAsync(r =>
            r.TableId == id
            && ActiveStatuses.Contains(r.Status)
            && r.ReservationDate > now);

        if (hasUpcoming)
        {
            return Result.Failure(
                "This table has upcoming reservations. Cancel them first, or deactivate the table instead.");
        }

        _uow.Tables.Remove(table);
        await _uow.SaveChangesAsync();

        return Result.Success();
    }
}
