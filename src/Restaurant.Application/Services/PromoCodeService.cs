using Microsoft.EntityFrameworkCore;                   // عشان ToListAsync وAsNoTracking
using Restaurant.Application.Common;                   // عشان Result
using Restaurant.Application.DTOs;                     // عشان PromoCodeDto
using Restaurant.Application.Interfaces.Repositories;  // عشان IUnitOfWork
using Restaurant.Application.Interfaces.Services;      // عشان IPromoCodeService وPromoValidationResult
using Restaurant.Application.Mappings;                 // عشان ApplicationMapper
using Restaurant.Domain.Enums;                         // عشان OrderStatus

namespace Restaurant.Application.Services; // مساحة اسم الـ Services

public class PromoCodeService : IPromoCodeService // بينفذ عقد أكواد الخصم
{
    private readonly IUnitOfWork _uow; // الـ Unit of Work

    public PromoCodeService(IUnitOfWork uow) => _uow = uow; // الـ Constructor Injection

    // userId اختياري: لو اتبعت، الحساب الواحد مينفعش يستخدم نفس الكود مرتين
    public async Task<Result<PromoValidationResult>> ValidateAsync(string code, decimal subTotal, string? userId = null)
    {
        var normalized = code.Trim().ToUpperInvariant(); // نوحّد الشكل: من غير مسافات وبحروف كبيرة

        var promo = await _uow.PromoCodes.FirstOrDefaultAsync(p => p.Code == normalized); // ندور على الكود

        if (promo is null)                                  // مش موجود
            return Result<PromoValidationResult>.Failure("Invalid promo code.");

        if (!promo.IsActive)                                // الأدمن أوقفه
            return Result<PromoValidationResult>.Failure("This promo code is no longer active.");

        if (promo.ExpiryDate <= DateTime.UtcNow)            // انتهى
            return Result<PromoValidationResult>.Failure("This promo code has expired.");

        if (promo.UsedCount >= promo.MaxUsage)              // استُهلك بالكامل
            return Result<PromoValidationResult>.Failure("This promo code has reached its usage limit.");

        // الحساب الواحد يستخدم الكود مرة واحدة بس (الطلب الملغي مبيتحسبش)
        if (userId is not null && await _uow.Orders.AnyAsync(o =>
                o.UserId == userId && o.PromoCodeId == promo.Id && o.Status != OrderStatus.Cancelled))
            return Result<PromoValidationResult>.Failure("You've already used this promo code.");

        // قيمة الخصم = المبلغ × النسبة ÷ 100، وبنقرّب لرقمين عشريين. الحرف m معناه decimal
        var discount = Math.Round(subTotal * promo.DiscountPercent / 100m, 2);

        return Result<PromoValidationResult>.Success(
            new PromoValidationResult(promo.Id, promo.DiscountPercent, discount)); // نرجع رقم الكود والنسبة والقيمة
    }

    public async Task<IReadOnlyList<PromoCodeDto>> GetAllAsync()
    {
        var promos = await _uow.PromoCodes.Query()
            .AsNoTracking()
            .OrderByDescending(p => p.CreatedAt) // الأحدث أول
            .ToListAsync();                      // الأكواد قليلة فمفيش مشكلة نجيبها كاملة

        return promos.Select(p => p.ToDto()).ToList(); // نحوّل في الذاكرة بـ Mapperly
    }

    public async Task<Result<int>> SaveAsync(PromoCodeDto dto)
    {
        var code = dto.Code.Trim().ToUpperInvariant(); // نخزن الكود دايماً بحروف كبيرة

        // نمنع التكرار، وبنستبعد الكود نفسه (p.Id != dto.Id) عشان التعديل يشتغل
        if (await _uow.PromoCodes.AnyAsync(p => p.Code == code && p.Id != dto.Id))
            return Result<int>.Failure("A promo code with this value already exists.");

        // الكود يفضل صالح طول اليوم اللي الأدمن اختاره: نهاية اليوم = بداية اليوم + يوم - لحظة
        var expiry = dto.ExpiryDate.Date.AddDays(1).AddTicks(-1);

        if (dto.Id == 0) // إضافة جديد
        {
            var entity = dto.ToEntity(); // DTO لـ Entity
            entity.Code = code;          // الكود المُوحّد
            entity.ExpiryDate = expiry;  // نهاية اليوم

            await _uow.PromoCodes.AddAsync(entity);
            await _uow.SaveChangesAsync();
            return Result<int>.Success(entity.Id);
        }

        var existing = await _uow.PromoCodes.GetByIdAsync(dto.Id); // تعديل: نجيب الكود الحالي
        if (existing is null) return Result<int>.Failure("Promo code not found.");

        dto.UpdateEntity(existing);   // ننقل القيم (من غير UsedCount)
        existing.Code = code;
        existing.ExpiryDate = expiry;

        _uow.PromoCodes.Update(existing);
        await _uow.SaveChangesAsync();
        return Result<int>.Success(existing.Id);
    }

    public async Task<Result> ToggleActiveAsync(int id)
    {
        var promo = await _uow.PromoCodes.GetByIdAsync(id);
        if (promo is null) return Result.Failure("Promo code not found.");

        promo.IsActive = !promo.IsActive; // اعكس الحالة
        _uow.PromoCodes.Update(promo);
        await _uow.SaveChangesAsync();
        return Result.Success();
    }

    public async Task<Result> DeleteAsync(int id)
    {
        var promo = await _uow.PromoCodes.GetByIdAsync(id);
        if (promo is null) return Result.Failure("Promo code not found.");

        _uow.PromoCodes.Remove(promo); // Soft Delete، فالطلبات القديمة اللي استخدمته تفضل سليمة
        await _uow.SaveChangesAsync();
        return Result.Success();
    }
}